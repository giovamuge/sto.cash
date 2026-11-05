import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import type { PaymentStatus } from "@/lib/api/types"

/** An amount in one currency and how many requests make it up. */
export type CurrencyTotal = {
	currency: string
	amount: number
	count: number
}

/** The counts beside the console's navigation, counted by the API. */
export type OwnerSummary = {
	payments: number
	/** Every status, zero where the owner has none. */
	paymentsByStatus: Record<PaymentStatus, number>
	needingReview: number
	payoutAccounts: number
	connectedMailboxes: number
	/** Pending requests summed per currency, the one with most requests first. */
	toCollect: CurrencyTotal[]
	/** Requests paid since `collectedSince`, summed per currency. */
	collected: CurrencyTotal[]
	collectedSince: string
}

/**
 * Deduplicated per request: the layout and the page below it both want the
 * counts, and neither should download a list to get them.
 */
export const getSummary = cache(() =>
	apiFetch<OwnerSummary>("/me/summary"),
)
