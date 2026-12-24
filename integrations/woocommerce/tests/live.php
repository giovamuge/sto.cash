<?php
/**
 * Run by integrations/live.sh through WP-CLI. `place` checks two orders out
 * through the store's own API and pays the older one; `check` looks at what
 * the event did, to that order and to the other.
 */

function expect(bool $holds, string $what): void
{
	if (!$holds) {
		WP_CLI::error($what);
	}
	WP_CLI::line("  ok $what");
}

/** @return array{0: array, 1: string} the body, and the cart it belongs to */
function call(string $method, string $url, ?array $body = null, array $headers = []): array
{
	$response = wp_remote_request($url, [
		'method' => $method,
		'timeout' => 30,
		'headers' => $headers + ['Content-Type' => 'application/json'],
		'body' => $body === null ? null : wp_json_encode($body),
	]);
	$text = is_wp_error($response) ? $response->get_error_message() : wp_remote_retrieve_body($response);
	$status = (int) wp_remote_retrieve_response_code($response);
	if ($status < 200 || $status > 299) {
		WP_CLI::error("$method $url: $status $text");
	}
	return [(array) json_decode($text, true), (string) wp_remote_retrieve_header($response, 'cart-token')];
}

/** The order placed as a customer would; its id. */
function checkout(int $product): int
{
	$store = 'http://shop/?rest_route=/wc/store/v1';
	[, $cart] = call('GET', "$store/cart");
	$headers = ['Cart-Token' => $cart];
	call('POST', "$store/cart/add-item", ['id' => $product, 'quantity' => 1], $headers);
	[$placed] = call('POST', "$store/checkout", [
		'payment_method' => 'stocash',
		'billing_address' => [
			'first_name' => 'Mario', 'last_name' => 'Rossi', 'address_1' => 'Via Roma 1',
			'city' => 'Firenze', 'state' => 'FI', 'postcode' => '50100', 'country' => 'IT',
			'email' => 'mario@example.com', 'phone' => '055000000',
		],
	], $headers);
	$url = $placed['payment_result']['redirect_url'] ?? '';
	expect(str_starts_with($url, 'http://payer/pay/PAY'), "checkout sends to the payer page ($url)");
	return (int) $placed['order_id'];
}

function place(): void
{
	$api = 'http://api:8080';
	$email = 'shop-' . wp_generate_password(8, false) . '@example.com';
	$login = ['email' => $email, 'password' => 'a long password'];
	call('POST', "$api/auth/register", $login + ['displayName' => 'Shop']);
	[$session] = call('POST', "$api/auth/sign-in", $login);
	$auth = ['Authorization' => 'Bearer ' . $session['token']];
	call('POST', "$api/dev/auth/me/verify-email", null, $auth);
	[$secret] = call('POST', "$api/webhooks/secret/rotate", null, $auth);
	[$key] = call('POST', "$api/api-keys", ['name' => 'Shop', 'scopes' => ['payments:write']], $auth);

	update_option('woocommerce_stocash_settings', [
		'enabled' => 'yes', 'title' => 'Bank transfer', 'description' => '',
		'api_url' => $api, 'site_url' => 'http://payer', 'payout_account' => '',
		'api_key' => $key['secret'], 'webhook_secret' => $secret['secret'],
	]);
	update_option('woocommerce_currency', 'EUR');
	update_option('woocommerce_coming_soon', 'no');

	$product = new WC_Product_Simple();
	$product->set_props(['name' => 'Mug', 'regular_price' => '12.50', 'virtual' => true, 'manage_stock' => true, 'stock_quantity' => 10]);
	$product->save();
	$paid = checkout($product->get_id());
	$waiting = checkout($product->get_id());

	$payment = wc_get_order($paid)->get_meta('_stocash_payment_id');
	call('POST', "$api/payments/$payment/mark-paid", null, $auth);
	update_option('stocash_live', [$product->get_id(), $paid, $waiting]);
}

function check(): void
{
	[$product, $paid, $waiting] = get_option('stocash_live');
	expect(wc_get_order($paid)->is_paid(), 'the paid order is paid');
	expect(wc_get_order($waiting)->has_status('on-hold'), 'the newer order still waits');
	expect(wc_get_product($product)->get_stock_quantity() === 8, 'each order took one from the stock');

	$forged = wp_remote_post('http://shop/?rest_route=/stocash/v1/events', [
		'headers' => ['StoCash-Signature' => 't=' . time() . ',v1=00'], 'body' => '{}',
	]);
	expect(wp_remote_retrieve_response_code($forged) === 401, 'an unsigned event is refused');
}

$args[0] === 'place' ? place() : check();
