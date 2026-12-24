<?php

defined('ABSPATH') || exit;

use Automattic\WooCommerce\Blocks\Payments\Integrations\AbstractPaymentMethodType;

/** The gateway in the block checkout, WooCommerce's default since 8.3. */
final class StoCash_Blocks extends AbstractPaymentMethodType
{
	protected $name = StoCash_Gateway::ID;

	public function initialize(): void
	{
		$this->settings = get_option('woocommerce_' . StoCash_Gateway::ID . '_settings', []);
	}

	public function is_active(): bool
	{
		return ($this->settings['enabled'] ?? 'no') === 'yes';
	}

	public function get_payment_method_script_handles(): array
	{
		wp_register_script(
			'stocash-blocks',
			plugins_url('assets/blocks.js', STOCASH_PLUGIN_FILE),
			['wc-blocks-registry', 'wc-settings', 'wp-element', 'wp-html-entities'],
			'0.1.0',
			true
		);
		return ['stocash-blocks'];
	}

	public function get_payment_method_data(): array
	{
		return [
			'title' => $this->settings['title'] ?? 'Bank transfer',
			'description' => $this->settings['description'] ?? '',
		];
	}
}
