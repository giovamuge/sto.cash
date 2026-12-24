<?php

defined('ABSPATH') || exit;

/**
 * POST /wp-json/stocash/v1/events: the events sto.cash posts for the
 * payments this shop created. Only a call signed with the shop's whsec_ key
 * is read. A payment.paid completes the order only when its amount and
 * currency are the order's (the PayPal IPN rule); anything else is a note
 * for the shop owner, never a completed order.
 */
final class StoCash_Events
{
	public const ROUTE_NAMESPACE = 'stocash/v1';
	public const ROUTE = '/events';
	private const META_EVENTS = '_stocash_events';

	public static function register(): void
	{
		register_rest_route(self::ROUTE_NAMESPACE, self::ROUTE, [
			'methods' => 'POST',
			'callback' => [self::class, 'receive'],
			// Authenticated by the signature, below: sto.cash has no WordPress login.
			'permission_callback' => '__return_true',
		]);
	}

	public static function receive(WP_REST_Request $request): WP_REST_Response
	{
		$gateway = WC()->payment_gateways()->payment_gateways()[StoCash_Gateway::ID] ?? null;
		$secret = $gateway ? (string) $gateway->get_option('webhook_secret') : '';
		if (!StoCash_Signature::verify($request->get_header('stocash_signature'), $request->get_body(), $secret)) {
			return new WP_REST_Response(['error' => 'invalid signature'], 401);
		}

		$event = json_decode($request->get_body(), true);
		$payment = $event['data'] ?? null;
		if (!is_array($payment) || empty($payment['id']) || empty($event['id'])) {
			return new WP_REST_Response(['error' => 'malformed event'], 400);
		}

		$orders = wc_get_orders(['limit' => 1, 'meta_key' => StoCash_Gateway::META_PAYMENT, 'meta_value' => $payment['id']]);
		$order = $orders[0] ?? null;
		if (!$order) {
			// Not this shop's: acknowledged, so it is not retried for nothing.
			return new WP_REST_Response(['status' => 'unknown payment'], 200);
		}

		$seen = (array) $order->get_meta(self::META_EVENTS);
		if (in_array($event['id'], $seen, true)) {
			return new WP_REST_Response(['status' => 'duplicate'], 200);
		}

		if (empty($event['livemode'])) {
			$order->add_order_note(__('Test event from sto.cash (test API key).', 'stocash'));
		}
		self::apply($order, (string) ($event['type'] ?? ''), $payment);
		$order->update_meta_data(self::META_EVENTS, array_slice([...$seen, $event['id']], -20));
		$order->save();

		return new WP_REST_Response(['status' => 'ok'], 200);
	}

	private static function apply(WC_Order $order, string $type, array $payment): void
	{
		switch ($type) {
			case 'payment.paid':
				$matches = wc_format_decimal($payment['amount'] ?? '', 2) === wc_format_decimal($order->get_total(), 2)
					&& strtoupper((string) ($payment['currency'] ?? '')) === strtoupper($order->get_currency());
				if (!$matches) {
					$order->add_order_note(__('sto.cash reported a payment that does not match this order\'s total: check it by hand.', 'stocash'));
				} elseif (!$order->is_paid()) {
					$order->add_order_note(__('Bank transfer seen by sto.cash.', 'stocash'));
					$order->payment_complete((string) $payment['token']);
				}
				break;
			case 'payment.needs_review':
				$order->add_order_note(__('sto.cash could not be sure this transfer is the order\'s: confirm it in the sto.cash console.', 'stocash'));
				break;
			case 'payment.expired':
				if ($order->has_status(['on-hold', 'pending'])) {
					$order->update_status('cancelled', __('Nobody paid the transfer in time (sto.cash).', 'stocash'));
				}
				break;
		}
	}
}
