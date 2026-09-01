import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"

export type PayoutAccount = {
	id: string
	displayName: string
	iban: string | null
	holderName: string | null
	bic: string | null
	payPalHandle: string | null
	satispayHandle: string | null
	isDefault: boolean
	supportsSepaQr: boolean
	createdAt: string
}

export type CreatePayoutAccountInput = {
	displayName: string
	iban?: string | null
	holderName?: string | null
	bic?: string | null
	payPalHandle?: string | null
	satispayHandle?: string | null
}

/** Deduplicated per request — see the note on `listPayments`. */
export const listPayoutAccounts = cache(() =>
	apiFetch<PayoutAccount[]>("/payout-accounts"),
)

export function createPayoutAccount(input: CreatePayoutAccountInput) {
	return apiFetch<PayoutAccount>("/payout-accounts", {
		method: "POST",
		body: input,
	})
}

export function setDefaultPayoutAccount(id: string) {
	return apiFetch<void>(`/payout-accounts/${id}/default`, {
		method: "POST",
	})
}

export function deletePayoutAccount(id: string) {
	return apiFetch<void>(`/payout-accounts/${id}`, {
		method: "DELETE",
	})
}
