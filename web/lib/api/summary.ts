import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import type { PaymentStatus } from "@/lib/api/types"

/** The counts beside the console's navigation, counted by the API. */
export type OwnerSummary = {
	payments: number
	/** Every status, zero where the owner has none. */
	paymentsByStatus: Record<PaymentStatus, number>
	needingReview: number
	payoutAccounts: number
	connectedMailboxes: number
}

/**
 * Deduplicated per request: the layout and the page below it both want the
 * counts, and neither should download a list to get them.
 */
export const getSummary = cache(() =>
	apiFetch<OwnerSummary>("/me/summary"),
)
