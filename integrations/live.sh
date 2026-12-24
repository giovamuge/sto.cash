#!/usr/bin/env bash
#
# The shop plugins in the real shops: WooCommerce and pretix, each placing
# orders against the sto.cash API and being told by the worker that one was
# paid. Everything runs in throwaway containers, on images built from here.
#
#   integrations/live.sh [woocommerce|pretix]     both when none is named
#
# Needs Docker. Downloads the official WordPress, MariaDB and pretix images,
# and WooCommerce from wordpress.org.

set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
only="${1:-}"
net=stocash-plugins
wp_image=wordpress:cli-php8.3

cleanup() {
	docker rm -f "$net-api" "$net-shop" "$net-db" "$net-tickets" >/dev/null 2>&1 || true
	docker volume rm "$net-data" "$net-wp" >/dev/null 2>&1 || true
	docker network rm "$net" >/dev/null 2>&1 || true
}
trap cleanup EXIT
cleanup

docker build -q --target api -t stocash:plugins "$root" >/dev/null
docker build -q --target worker -t stocash-worker:plugins "$root" >/dev/null
docker network create "$net" >/dev/null

# Self-hosted, because a Cloud deployment refuses callbacks to private addresses.
docker run -d --name "$net-api" --network "$net" --network-alias api \
	-v "$net-data:/data" -e ASPNETCORE_ENVIRONMENT=Development \
	-e Deployment__Mode=SelfHosted -e RateLimits__AuthPerMinute=1000 \
	stocash:plugins >/dev/null

deliver_events() {
	docker run --rm --network "$net" -v "$net-data:/data" \
		-e Deployment__Mode=SelfHosted stocash-worker:plugins >/dev/null
}

wp() {
	docker run --rm --network "$net" --user 33:33 --volumes-from "$net-shop" \
		-e WORDPRESS_DB_HOST=db -e WORDPRESS_DB_USER=wp \
		-e WORDPRESS_DB_PASSWORD=wp -e WORDPRESS_DB_NAME=wp \
		-e WP_CLI_CACHE_DIR=/tmp/wp -v "$root/integrations/woocommerce/tests:/tests:ro" \
		"$wp_image" php -d memory_limit=512M /usr/local/bin/wp --quiet "$@"
}

woocommerce() {
	docker run -d --name "$net-db" --network "$net" --network-alias db \
		-e MARIADB_DATABASE=wp -e MARIADB_USER=wp -e MARIADB_PASSWORD=wp \
		-e MARIADB_RANDOM_ROOT_PASSWORD=1 mariadb:11 >/dev/null
	docker run -d --name "$net-shop" --network "$net" --network-alias shop \
		-v "$net-wp:/var/www/html" \
		-v "$root/integrations/woocommerce/stocash:/var/www/html/wp-content/plugins/stocash:ro" \
		-e WORDPRESS_DB_HOST=db -e WORDPRESS_DB_USER=wp \
		-e WORDPRESS_DB_PASSWORD=wp -e WORDPRESS_DB_NAME=wp \
		wordpress:php8.3-apache >/dev/null

	for _ in $(seq 60); do
		wp core install --url=http://shop --title=Shop --admin_user=admin \
			--admin_password=admin --admin_email=shop@example.com \
			--skip-email 2>/dev/null && break
		sleep 1
	done
	# Together: WooCommerce's first cron run can undo a second activation.
	wp plugin install woocommerce
	wp plugin activate woocommerce stocash
	wp plugin is-active stocash

	# The two places WooCommerce may keep its orders.
	local storage
	for storage in yes no; do
		# WooCommerce refuses to switch while an order is only in one of them.
		wp wc hpos sync
		wp option update woocommerce_custom_orders_table_enabled "$storage"
		wp eval-file /tests/live.php place
		deliver_events
		wp eval-file /tests/live.php check
	done
}

pretix() {
	docker run --name "$net-tickets" --network "$net" --network-alias tickets \
		--platform linux/amd64 -d --user root --entrypoint sleep \
		-v "$root/integrations/pretix:/plugin:ro" \
		pretix/standalone:stable infinity >/dev/null
	docker exec "$net-tickets" bash /plugin/tests/live_setup.sh
	docker exec "$net-tickets" python3 /plugin/tests/live_order.py place
	deliver_events
	docker exec "$net-tickets" python3 /plugin/tests/live_order.py check
}

[[ "$only" == pretix ]] || woocommerce
[[ "$only" == woocommerce ]] || pretix
printf '\n✔ plugins passed\n'
