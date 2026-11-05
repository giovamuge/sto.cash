import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import { path } from "@/lib/api/url"

export type PayoutAccount = {
	id: string
	displayName: string
	iban: string | null
	holderName: string | null
	bic: string | null
	payPalHandle: string | null
	satispayHandle: string | null
	revolutHandle: string | null
	isDefault: boolean
	supportsSepaQr: boolean
	/**
	 * The bank sender whose mail reports on this account, or null when
	 * nothing watches it. Accounts at one bank on one email share it.
	 */
	notificationSourceId: string | null
	createdAt: string
}

export type CreatePayoutAccountInput = {
	displayName: string
	iban?: string | null
	holderName?: string | null
	bic?: string | null
	payPalHandle?: string | null
	satispayHandle?: string | null
	revolutHandle?: string | null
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

/** Replaces the name and every method at once — the API's edit is total. */
export function updatePayoutAccount(
	id: string,
	input: CreatePayoutAccountInput,
) {
	return apiFetch<PayoutAccount>(path`/payout-accounts/${id}`, {
		method: "PUT",
		body: input,
	})
}

export function setDefaultPayoutAccount(id: string) {
	return apiFetch<void>(path`/payout-accounts/${id}/default`, {
		method: "POST",
	})
}

export function deletePayoutAccount(id: string) {
	return apiFetch<void>(path`/payout-accounts/${id}`, {
		method: "DELETE",
	})
}

export type EnableDetectionInput = {
	connectedMailboxId: string
	displayName: string
	senderPattern: string
	contentKeywords?: readonly string[] | null
	amountLabel?: string | null
	ibanLabel?: string | null
	debtorLabel?: string | null
}

/**
 * Payments into this account are noticed automatically, from the bank's mail
 * to that email. The bank's sender is shared with any other account at the
 * same bank there: its mail rarely says which account the money reached.
 */
export function enableDetection(
	id: string,
	input: EnableDetectionInput,
) {
	return apiFetch<PayoutAccount>(
		path`/payout-accounts/${id}/detection`,
		{
			method: "PUT",
			body: input,
		},
	)
}

/** Stops watching; the bank's sender goes once no account uses it. */
export function disableDetection(id: string) {
	return apiFetch<void>(path`/payout-accounts/${id}/detection`, {
		method: "DELETE",
	})
}
