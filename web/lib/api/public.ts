import "server-only"

import type { PaymentStatus } from "@/lib/api/types"

/**
 * The payer's view of a payment.
 *
 * Fetched without the shared client on purpose: `apiFetch` attaches the
 * session cookie, and this route is reached by someone who has no session and
 * must not be given one. Keeping it separate means a future change to the
 * authenticated client cannot accidentally start sending credentials from a
 * public page.
 */
export type PublicPayee = {
	iban: string | null
	holderName: string | null
	bic: string | null
	payPalHandle: string | null
	satispayHandle: string | null
}

export type PublicPayment = {
	token: string
	amount: number
	currency: string
	status: PaymentStatus
	expiresAt: string
	/** Null when the owner has configured no payout account yet. */
	payee: PublicPayee | null
}

const BASE_URL =
	process.env.STOCASH_API_URL ?? "http://localhost:5145"

export async function getPublicPayment(
	token: string,
): Promise<PublicPayment | null> {
	const response = await fetch(
		`${BASE_URL}/pay/${encodeURIComponent(token)}`,
		{ cache: "no-store" },
	)

	// 404 for unknown, 429 when the API's rate limit kicks in. Neither is
	// worth distinguishing to a payer who just wants to know what to pay.
	if (!response.ok) {
		return null
	}

	return (await response.json()) as PublicPayment
}
