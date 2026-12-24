import "server-only"

import { cache } from "react"

import { ApiError, apiFetch } from "@/lib/api/client"
import { path } from "@/lib/api/url"
import type { BankConnection, BankInstitution } from "@/lib/api/types"

/** Deduplicated per request — see the note on `listPayments`. */
export const listBankConnections = cache(() =>
	apiFetch<BankConnection[]>("/bank-connections"),
)

/**
 * The banks that can be connected in a country, or null when this
 * installation has no bank feed (501): then the option is not offered.
 */
export async function listBankInstitutions(
	country: string,
): Promise<BankInstitution[] | null> {
	try {
		return await apiFetch<BankInstitution[]>(
			`/bank-connections/institutions?country=${encodeURIComponent(country)}`,
		)
	} catch (error) {
		if (error instanceof ApiError && error.status === 501) {
			return null
		}
		throw error
	}
}

/** The bank's consent page, where the owner gives read-only access. */
export function authorizeBank(input: {
	institution: string
	country: string
	returnUrl: string
}) {
	return apiFetch<{ url: string }>("/bank-connections/authorize", {
		method: "POST",
		body: input,
	})
}

/** Stops reading the account; the last account of a consent closes it at the bank. */
export function disconnectBank(id: string) {
	return apiFetch<void>(path`/bank-connections/${id}`, {
		method: "DELETE",
	})
}
