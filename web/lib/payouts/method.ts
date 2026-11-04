import type { PayoutAccount } from "@/lib/api/payouts"

/**
 * The four ways a payee can be paid, each rendered by its own card.
 *
 * The API stores one flexible record with every field nullable, which is right
 * for a wire format but wrong for a form: asking someone to fill "IBAN, holder,
 * BIC, PayPal handle, Satispay handle" in one panel and leave most of it blank
 * is the experience being replaced here. So the UI narrows it — you pick a
 * kind, you get the three or four fields that kind actually needs, and the
 * record that reaches the API has exactly one method populated.
 *
 * Reading the kind back out is therefore a matter of seeing which field
 * survived. A record with several set is still legal server-side (older ones
 * may have it), so `methodsOf` returns every kind present rather than pretending
 * there is only one.
 */
export type PayoutMethodKind =
	"iban" | "paypal" | "revolut" | "satispay"

export const PAYOUT_METHOD_KINDS: readonly PayoutMethodKind[] = [
	"iban",
	"paypal",
	"revolut",
	"satispay",
]

export function methodsOf(
	account: PayoutAccount,
): readonly PayoutMethodKind[] {
	const kinds: PayoutMethodKind[] = []

	if (account.iban) {
		kinds.push("iban")
	}

	if (account.payPalHandle) {
		kinds.push("paypal")
	}

	if (account.revolutHandle) {
		kinds.push("revolut")
	}

	if (account.satispayHandle) {
		kinds.push("satispay")
	}

	return kinds
}

/**
 * The kind a card should present itself as. A mixed record is shown as the
 * bank transfer it mostly is, because that is the method carrying the QR code
 * and the reconciliation filter.
 */
export function primaryMethodOf(
	account: PayoutAccount,
): PayoutMethodKind | null {
	return methodsOf(account)[0] ?? null
}

/**
 * What an account is shown as, always one of the four: an account with no
 * method at all (the API does not issue one) is a bank transfer, the method
 * the others are exceptions to. The phone's twin is PayoutKinds.Of.
 */
export function displayKindOf(
	account: PayoutAccount,
): PayoutMethodKind {
	return primaryMethodOf(account) ?? "iban"
}

/** The handle a non-bank account carries, whichever method it is. */
export function handleOf(account: PayoutAccount): string | null {
	return (
		account.payPalHandle ??
		account.revolutHandle ??
		account.satispayHandle ??
		null
	)
}
