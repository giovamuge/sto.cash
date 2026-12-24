<?php

defined('ABSPATH') || exit;

/**
 * Pay by bank transfer. Placing the order asks sto.cash for a payment of the
 * order's total (keyed by the order, so a retried checkout asks once) and
 * leaves the order on hold; the customer is sent to the payer page with the
 * IBAN and the reference, which brings them back to the order. sto.cash posts payment.paid when the transfer is seen,
 * and StoCash_Events completes the order.
 */
final class StoCash_Gateway extends WC_Payment_Gateway
{
	public const ID = 'stocash';
	public const META_PAYMENT = '_stocash_payment_id';
	public const META_TOKEN = '_stocash_token';

	public function __construct()
	{
		$this->id = self::ID;
		$this->method_title = 'sto.cash';
		$this->method_description = __('Bank transfer, completed on its own when sto.cash sees it arrive.', 'stocash');
		$this->has_fields = false;
		$this->supports = ['products'];

		$this->init_form_fields();
		$this->init_settings();
		$this->title = $this->get_option('title');
		$this->description = $this->get_option('description');

		add_action('woocommerce_update_options_payment_gateways_' . $this->id, [$this, 'process_admin_options']);
		add_action('woocommerce_thankyou_' . $this->id, [$this, 'thankyou']);
		add_action('woocommerce_email_before_order_table', [$this, 'email'], 10, 3);
	}

	public function init_form_fields(): void
	{
		$this->form_fields = [
			'enabled' => ['title' => __('Enable', 'stocash'), 'type' => 'checkbox', 'default' => 'no'],
			'title' => ['title' => __('Title', 'stocash'), 'type' => 'text', 'default' => __('Bank transfer', 'stocash')],
			'description' => [
				'title' => __('Description', 'stocash'),
				'type' => 'textarea',
				'default' => __('After the order you get the IBAN and the reference to use. The order is confirmed when the transfer arrives.', 'stocash'),
			],
			'api_url' => ['title' => __('API URL', 'stocash'), 'type' => 'text', 'default' => 'https://api.sto.cash'],
			'site_url' => ['title' => __('Payer page URL', 'stocash'), 'type' => 'text', 'default' => 'https://sto.cash'],
			'api_key' => [
				'title' => __('API key', 'stocash'),
				'type' => 'password',
				'description' => __('A key with the payments:write scope; a test key (sk_test_) for trying it out.', 'stocash'),
			],
			'webhook_secret' => [
				'title' => __('Signing key', 'stocash'),
				'type' => 'password',
				'description' => __('The whsec_ key from POST /webhooks/secret/rotate. Events are refused without it.', 'stocash'),
			],
			'payout_account' => [
				'title' => __('Payout account id', 'stocash'),
				'type' => 'text',
				'description' => __('Optional: the default account otherwise.', 'stocash'),
			],
		];
	}

	public function process_payment($order_id): array
	{
		$order = wc_get_order($order_id);
		$body = [
			'amount' => (float) $order->get_total(),
			'currency' => $order->get_currency(),
			'reference' => (string) $order->get_order_number(),
			'metadata' => ['orderId' => (string) $order->get_id(), 'source' => 'woocommerce'],
			'payerEmail' => $order->get_billing_email(),
			'payerName' => trim($order->get_formatted_billing_full_name()),
			'description' => sprintf(__('Order %s', 'stocash'), $order->get_order_number()),
			'callbackUrl' => rest_url(StoCash_Events::ROUTE_NAMESPACE . StoCash_Events::ROUTE),
			// Hosted checkout: from the payer page back to the order, paid or not.
			'successUrl' => $this->get_return_url($order),
			'cancelUrl' => $this->get_return_url($order),
		];
		if ($this->get_option('payout_account') !== '') {
			$body['payoutAccountId'] = $this->get_option('payout_account');
		}

		$response = wp_remote_post(rtrim($this->get_option('api_url'), '/') . '/payments', [
			'timeout' => 20,
			'headers' => [
				'Authorization' => 'Bearer ' . $this->get_option('api_key'),
				'Content-Type' => 'application/json',
				// The order and this shop: a retried checkout reuses the payment.
				'Idempotency-Key' => 'wc-' . substr(md5(home_url()), 0, 8) . '-' . $order->get_id(),
			],
			'body' => wp_json_encode($body),
		]);
		$status = wp_remote_retrieve_response_code($response);
		$payment = json_decode(wp_remote_retrieve_body($response), true);
		if (is_wp_error($response) || ($status !== 200 && $status !== 201) || empty($payment['token'])) {
			wc_get_logger()->error('sto.cash refused the payment: ' . (is_wp_error($response) ? $response->get_error_message() : $status), ['source' => 'stocash']);
			wc_add_notice(__('The transfer could not be prepared. Try again in a moment.', 'stocash'), 'error');
			return ['result' => 'failure'];
		}

		$order->update_meta_data(self::META_PAYMENT, $payment['id']);
		$order->update_meta_data(self::META_TOKEN, $payment['token']);
		$order->update_status('on-hold', __('Waiting for the bank transfer (sto.cash).', 'stocash'));
		wc_reduce_stock_levels($order->get_id());
		WC()->cart->empty_cart();

		return ['result' => 'success', 'redirect' => $this->payer_page($order) ?? $this->get_return_url($order)];
	}

	public function payer_page(WC_Order $order): ?string
	{
		$token = $order->get_meta(self::META_TOKEN);
		return $token ? rtrim($this->get_option('site_url'), '/') . '/pay/' . rawurlencode($token) : null;
	}

	public function thankyou($order_id): void
	{
		$order = wc_get_order($order_id);
		if ($order && $order->has_status('on-hold') && ($url = $this->payer_page($order))) {
			printf(
				'<p>%s <a href="%s">%s</a></p>',
				esc_html__('The IBAN, the amount and the reference to use are on your payment page:', 'stocash'),
				esc_url($url),
				esc_html__('pay by bank transfer', 'stocash')
			);
		}
	}

	public function email($order, $sent_to_admin, $plain_text): void
	{
		if ($sent_to_admin || $order->get_payment_method() !== self::ID || !$order->has_status('on-hold')) {
			return;
		}
		if ($url = $this->payer_page($order)) {
			echo $plain_text
				? esc_html__('Pay by bank transfer:', 'stocash') . ' ' . esc_url_raw($url) . "\n\n"
				: '<p>' . esc_html__('Pay by bank transfer:', 'stocash') . ' <a href="' . esc_url($url) . '">' . esc_html($url) . '</a></p>';
		}
	}
}
