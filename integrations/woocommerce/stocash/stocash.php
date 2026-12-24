<?php
/**
 * Plugin Name: sto.cash bank transfer
 * Description: Bank transfer checkout: the order waits on hold until sto.cash sees the transfer arrive, then completes itself.
 * Version: 0.1.0
 * Requires at least: 6.4
 * Requires PHP: 8.1
 * WC requires at least: 8.0
 * Text Domain: stocash
 * License: FSL-1.1-ALv2
 */

defined('ABSPATH') || exit;

define('STOCASH_PLUGIN_FILE', __FILE__);

add_action('before_woocommerce_init', static function (): void {
	if (class_exists(\Automattic\WooCommerce\Utilities\FeaturesUtil::class)) {
		\Automattic\WooCommerce\Utilities\FeaturesUtil::declare_compatibility('custom_order_tables', __FILE__, true);
		\Automattic\WooCommerce\Utilities\FeaturesUtil::declare_compatibility('cart_checkout_blocks', __FILE__, true);
	}
});

add_action('plugins_loaded', static function (): void {
	if (!class_exists('WC_Payment_Gateway')) {
		return;
	}

	require_once __DIR__ . '/includes/class-stocash-signature.php';
	require_once __DIR__ . '/includes/class-stocash-gateway.php';
	require_once __DIR__ . '/includes/class-stocash-events.php';

	add_filter('woocommerce_payment_gateways', static function (array $gateways): array {
		$gateways[] = StoCash_Gateway::class;
		return $gateways;
	});
	add_action('rest_api_init', [StoCash_Events::class, 'register']);
});

add_action('woocommerce_blocks_loaded', static function (): void {
	if (!class_exists(\Automattic\WooCommerce\Blocks\Payments\Integrations\AbstractPaymentMethodType::class)) {
		return;
	}

	require_once __DIR__ . '/includes/class-stocash-blocks.php';
	add_action(
		'woocommerce_blocks_payment_method_type_registration',
		static function ($registry): void {
			$registry->register(new StoCash_Blocks());
		}
	);
});
