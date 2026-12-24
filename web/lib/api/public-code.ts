import "server-only"

import type { CodeAvailability } from "@/lib/api/payment-codes"
import { callerHeaders } from "@/lib/api/caller"
import { apiUrl, path } from "@/lib/api/url"

/**
 * A visitor's view of sto.cash/{slug}/{code}: the price and whose it is.
 * Fetched without the authenticated client, like the payer page: the visitor
 * has no session and must never be sent one by accident.
 */
export type PublicCode = {
	displayName: string
	code: string
	title: string
	amount: number
	currency: string
	maxQuantity: number
	availability: CodeAvailability
}

export type PublicCodeResult =
	| { kind: "found"; code: PublicCode }
	| { kind: "notFound" }
	| { kind: "unavailable" }

/** Labels only: the amount and the account belong to the code. */
export type CodePaymentInput = {
	reference: string | null
	name: string | null
	email: string | null
	quantity: number
}

export type CodePaymentResult =
	| { kind: "ok"; token: string }
	| { kind: "invalid" }
	| { kind: "closed" }
	| { kind: "busy" }
	| { kind: "notFound" }
	| { kind: "unavailable" }

export async function getPublicCode(
	slug: string,
	code: string,
): Promise<PublicCodeResult> {
	let response: Response
	try {
		response = await fetch(
			apiUrl(path`/u/${slug}/codes/${code}`),
			{
				headers: await callerHeaders(),
				cache: "no-store",
			},
		)
	} catch {
		return { kind: "unavailable" }
	}

	if (!response.ok) {
		return response.status === 404
			? { kind: "notFound" }
			: { kind: "unavailable" }
	}

	return {
		kind: "found",
		code: (await response.json()) as PublicCode,
	}
}

export async function requestCodePayment(
	slug: string,
	code: string,
	input: CodePaymentInput,
): Promise<CodePaymentResult> {
	let response: Response
	try {
		response = await fetch(
			apiUrl(path`/u/${slug}/codes/${code}/payments`),
			{
				method: "POST",
				headers: {
					...(await callerHeaders()),
					"Content-Type": "application/json",
				},
				body: JSON.stringify(input),
				cache: "no-store",
			},
		)
	} catch {
		return { kind: "unavailable" }
	}

	if (response.ok) {
		const body = (await response.json()) as { token: string }
		return { kind: "ok", token: body.token }
	}

	if (response.status === 400) {
		return { kind: "invalid" }
	}

	if (response.status === 404) {
		return { kind: "notFound" }
	}

	if (response.status === 409) {
		const problem = (await response.json().catch(() => null)) as {
			code?: string
		} | null
		return problem?.code === "code_busy"
			? { kind: "busy" }
			: { kind: "closed" }
	}

	return { kind: "unavailable" }
}
