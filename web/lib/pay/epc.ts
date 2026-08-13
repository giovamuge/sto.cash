/**
 * Builds the payload of an EPC069-12 QR code — the "GiroCode" most European
 * banking apps read to pre-fill a SEPA credit transfer.
 *
 * The format is deliberately dull: twelve lines, in a fixed order, separated
 * by newlines. What matters is the constraints, because a payload that
 * violates one is not rejected loudly — it is scanned and silently produces a
 * wrong transfer:
 *
 * - **331 bytes maximum**, counted as UTF-8, not characters.
 * - Amount is `EUR` followed by the value with a dot, 0.01 to 999999999.99.
 * - Remittance information is capped at 140 characters, and is the field the
 *   payment token goes in. That is the same field the bank later echoes into
 *   its notification email, which is what closes the loop back to automatic
 *   reconciliation.
 * - Beneficiary name is capped at 70 characters and is mandatory.
 * - Structured *reference* and unstructured *information* are mutually
 *   exclusive; StoCash always uses the unstructured one, because a payment
 *   token is not an ISO 11649 creditor reference.
 */

export type EpcInput = {
	holderName: string
	iban: string
	amount: number
	/** Goes into the remittance information — the payment token. */
	reference: string
	bic?: string | null
}

export const EPC_MAX_BYTES = 331
const MAX_NAME = 70
const MAX_REMITTANCE = 140

export class EpcPayloadError extends Error {}

export function buildEpcPayload(input: EpcInput): string {
	const name = input.holderName.trim().slice(0, MAX_NAME)
	const iban = input.iban.replace(/\s+/g, "").toUpperCase()
	const reference = input.reference.trim().slice(0, MAX_REMITTANCE)

	if (name.length === 0) {
		throw new EpcPayloadError("A beneficiary name is required.")
	}

	if (iban.length === 0) {
		throw new EpcPayloadError("An IBAN is required.")
	}

	if (!(input.amount > 0) || input.amount > 999999999.99) {
		throw new EpcPayloadError(
			"Amount is outside the range EPC allows.",
		)
	}

	const lines = [
		"BCD", // service tag
		"002", // version 2 — BIC optional
		"1", // UTF-8
		"SCT", // SEPA Credit Transfer
		(input.bic ?? "").trim().toUpperCase(),
		name,
		iban,
		`EUR${input.amount.toFixed(2)}`,
		"", // purpose code
		"", // structured reference — mutually exclusive with the next line
		reference, // unstructured remittance information
		"", // beneficiary-to-originator note
	]

	const payload = lines.join("\n")

	// Checked in bytes rather than characters: an accented holder name costs
	// two, and the limit is on the encoded length.
	if (new TextEncoder().encode(payload).length > EPC_MAX_BYTES) {
		throw new EpcPayloadError(
			`Payload exceeds the ${EPC_MAX_BYTES}-byte EPC limit.`,
		)
	}

	return payload
}

/**
 * `paypal.me` accepts the amount and currency in the path. It has no
 * reference field, which is why the token has to be shown separately with an
 * instruction to paste it into the note.
 */
export function payPalLink(handle: string, amount: number): string {
	return `https://paypal.me/${encodeURIComponent(handle)}/${amount.toFixed(2)}EUR`
}

/** Satispay likewise carries no reference field. */
export function satispayLink(handle: string): string {
	return `https://www.satispay.com/app/pay/${encodeURIComponent(handle)}`
}
