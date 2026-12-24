<?php

defined('ABSPATH') || exit;

/**
 * Checks `StoCash-Signature: t=<seconds>,v1=<hex>`: an HMAC-SHA256 keyed with
 * the account's whsec_ key over "{t}.{raw body}", at most five minutes old.
 */
final class StoCash_Signature
{
	public const TOLERANCE_SECONDS = 300;

	public static function verify(?string $header, string $body, string $secret, ?int $now = null): bool
	{
		if ($header === null || $header === '' || $secret === '') {
			return false;
		}

		$parts = [];
		foreach (explode(',', $header) as $part) {
			$pair = explode('=', trim($part), 2);
			if (count($pair) === 2) {
				$parts[$pair[0]] = $pair[1];
			}
		}

		$timestamp = $parts['t'] ?? '';
		$given = strtolower($parts['v1'] ?? '');
		if (!ctype_digit($timestamp) || $given === '' || !ctype_xdigit($given)) {
			return false;
		}
		if (abs(($now ?? time()) - (int) $timestamp) > self::TOLERANCE_SECONDS) {
			return false;
		}

		return hash_equals(hash_hmac('sha256', $timestamp . '.' . $body, $secret), $given);
	}
}
