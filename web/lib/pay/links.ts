/**
 * Links that open a payment app on the payer's side.
 *
 * Only PayPal is known to accept an amount in the URL. Satispay and Revolut
 * links are built without one on purpose: their amount-carrying formats are
 * created inside the apps and are not stably documented, and a wrong format
 * does not fail — it opens a transfer with the wrong amount or to the wrong
 * profile. The page states the amount and the reference beside the button
 * instead, which is the failure mode that costs a payer one extra tap.
 */

export type HandleMethod = "paypal" | "satispay" | "revolut"

/**
 * `paypal.me` accepts the amount and currency in the path. It has no
 * reference field, which is why the token has to be shown separately with an
 * instruction to paste it into the note.
 */
export function payPalLink(
	handle: string,
	amount?: number,
	currency = "EUR",
): string {
	const base = `https://paypal.me/${encodeURIComponent(handle)}`
	// The request's own currency: a fixed EUR opened a USD request for the
	// same number in euros.
	return amount === undefined
		? base
		: `${base}/${amount.toFixed(2)}${currency.toUpperCase()}`
}

/** Satispay likewise carries no reference field. */
export function satispayLink(handle: string): string {
	return `https://www.satispay.com/app/pay/${encodeURIComponent(handle)}`
}

/** A Revtag profile; the payer enters the amount in the app. */
export function revolutLink(handle: string): string {
	return `https://revolut.me/${encodeURIComponent(handle)}`
}

/** The profile link for a handle, with the amount only where it is safe. */
export function handleLink(
	method: HandleMethod,
	handle: string,
	amount?: number,
): string {
	switch (method) {
		case "paypal":
			return payPalLink(handle, amount)
		case "satispay":
			return satispayLink(handle)
		case "revolut":
			return revolutLink(handle)
	}
}
