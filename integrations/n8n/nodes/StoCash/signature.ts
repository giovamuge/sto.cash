import { createHmac, timingSafeEqual } from "node:crypto";

/** How old a signed call may be: enough for clock drift, too little to replay. */
export const TOLERANCE_SECONDS = 300;

/**
 * Checks a `StoCash-Signature: t=<seconds>,v1=<hex>` header: an HMAC-SHA256,
 * keyed with the account's whsec_ key, over `{t}.{raw body}`.
 */
export function verifySignature(
	header: string | undefined,
	rawBody: string | Buffer,
	secret: string,
	nowSeconds: number = Math.floor(Date.now() / 1000),
): boolean {
	if (!header) {
		return false;
	}

	const parts = new Map(
		header.split(",").map((part) => {
			const at = part.indexOf("=");
			return [part.slice(0, at).trim(), part.slice(at + 1).trim()] as const;
		}),
	);
	const timestamp = Number(parts.get("t"));
	const given = parts.get("v1");
	if (!Number.isInteger(timestamp) || !given || !/^[0-9a-f]+$/i.test(given)) {
		return false;
	}
	if (Math.abs(nowSeconds - timestamp) > TOLERANCE_SECONDS) {
		return false;
	}

	const expected = createHmac("sha256", secret).update(`${timestamp}.`).update(rawBody).digest();
	const actual = Buffer.from(given, "hex");
	return actual.length === expected.length && timingSafeEqual(actual, expected);
}
