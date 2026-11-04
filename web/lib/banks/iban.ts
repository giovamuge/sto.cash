/**
 * What can be said about an IBAN from its characters alone: its shape, its
 * check digits, how to show it. No register of banks, so this is cheap to ship
 * to the browser, where an IBAN is checked as it is typed; naming the bank is
 * `bankFromIban`, which carries the register and stays out of the client.
 */

/** Strips the formatting people paste or type by hand. */
export function normalizeIban(value: string): string {
	return value.replace(/[\s-]/g, "").toUpperCase()
}

/**
 * Shape check only. Enough to decide whether the institution code is worth
 * reading; whether the IBAN is actually right is `isValidIban`.
 */
export function looksLikeIban(value: string): boolean {
	return /^[A-Z]{2}\d{2}[A-Z0-9]{11,30}$/.test(normalizeIban(value))
}

/**
 * ISO 13616 mod-97 — the same check the API applies to a payout account, run
 * here so a mistyped digit is caught while the field still has focus rather
 * than after a round trip. Computed digit by digit, so no bigint and no
 * intermediate string of expanded letters.
 */
export function isValidIban(value: string): boolean {
	const iban = normalizeIban(value)
	if (!looksLikeIban(iban)) {
		return false
	}

	let remainder = 0
	for (let index = 0; index < iban.length; index++) {
		const code = iban.charCodeAt((index + 4) % iban.length)
		remainder =
			code >= 65
				? (remainder * 100 + (code - 55)) % 97
				: (remainder * 10 + (code - 48)) % 97
	}

	return remainder === 1
}

/**
 * The national institution code, or null when the country is one this does not
 * know how to read.
 */
export function institutionCode(value: string): string | null {
	const iban = normalizeIban(value)

	if (!looksLikeIban(iban)) {
		return null
	}

	// IT: IT kk C AAAAA BBBBB ccccccccccc — check digits, CIN, ABI, CAB.
	if (iban.startsWith("IT") && iban.length >= 10) {
		return iban.slice(5, 10)
	}

	return null
}

/**
 * Groups an IBAN in fours for display. Reading a 27-character string back to
 * check it against a bank statement is the one thing a payer actually does
 * with it, and unbroken it is close to impossible.
 */
export function formatIban(value: string): string {
	return normalizeIban(value)
		.replace(/(.{4})/g, "$1 ")
		.trim()
}
