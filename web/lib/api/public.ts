import "server-only"

import type { PaymentStatus } from "@/lib/api/types"
import { callerHeaders } from "@/lib/api/caller"
import { apiUrl, path } from "@/lib/api/url"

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
	revolutHandle: string | null
}

export type PublicPayment = {
	token: string
	amount: number
	currency: string
	status: PaymentStatus
	expiresAt: string
	description: string | null
	dueDate: string | null
	/** Null when the owner has configured no payout account yet. */
	payee: PublicPayee | null
	/**
	 * Hosted checkout: the integrator's site to go back to — its success URL
	 * once paid, its cancel URL before. Null for an ordinary request.
	 */
	returnUrl: string | null
}

/**
 * Three outcomes, not two.
 *
 * "Unknown token" and "the API is not answering" used to collapse into the
 * same `null`, which told the payer their payment did not exist when in fact
 * nobody could say — the worst possible answer to give someone holding a
 * payment request. They stay separate here so the page can say which it was.
 *
 * A discriminated result rather than a thrown error keeps this module free of
 * the authenticated client, which is the whole reason it fetches by hand.
 */
export type PublicPaymentResult =
	| { kind: "found"; payment: PublicPayment }
	| { kind: "notFound" }
	| { kind: "unavailable" }

export async function getPublicPayment(
	token: string,
): Promise<PublicPaymentResult> {
	let response: Response
	try {
		response = await fetch(apiUrl(path`/pay/${token}`), {
			headers: await callerHeaders(),
			cache: "no-store",
		})
	} catch {
		return { kind: "unavailable" }
	}

	// Only a 404 says the link is wrong. The rate limit is per address, and
	// many payers can share one: a 429 must not tell them to ask for a new link.
	if (!response.ok) {
		return response.status === 404
			? { kind: "notFound" }
			: { kind: "unavailable" }
	}

	return {
		kind: "found",
		payment: (await response.json()) as PublicPayment,
	}
}
