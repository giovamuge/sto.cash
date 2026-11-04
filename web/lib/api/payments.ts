import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import { path } from "@/lib/api/url"
import type {
	CreatePaymentInput,
	Payment,
	PaymentStatus,
} from "@/lib/api/types"

const readPayments = cache((status: PaymentStatus | "") =>
	apiFetch<Payment[]>(
		status ? path`/payments?status=${status}` : "/payments",
	),
)

/**
 * Deduplicated per request: the sidebar counts payments and the page below it
 * lists them, and those are the same read. `cache` collapses them into one call
 * without either side knowing about the other. It keys on its arguments as
 * given, so "no filter" is one key here — `listPayments()` and
 * `listPayments(undefined)` are different calls to `cache`, and used to be two
 * requests.
 */
export function listPayments(status?: PaymentStatus) {
	return readPayments(status ?? "")
}

export function getPayment(id: string) {
	return apiFetch<Payment>(path`/payments/${id}`)
}

export type PaymentLinkEvent = {
	kind: "Opened" | "MethodSelected" | "TokenCopied"
	method: "SepaTransfer" | "PayPal" | "Satispay" | "Revolut" | null
	occurredAt: string
}

/** Newest first, as the API returns it. */
export function getPaymentActivity(id: string) {
	return apiFetch<PaymentLinkEvent[]>(
		path`/payments/${id}/activity`,
	)
}

export function createPayment(input: CreatePaymentInput) {
	return apiFetch<Payment>("/payments", {
		method: "POST",
		body: input,
	})
}

export type PaymentNotice = {
	kind:
		| "Request"
		| "Reminder"
		| "Overdue"
		| "Receipt"
		| "OwnerPaid"
		| "OwnerOverdue"
	sentAt: string
}

/** The emails this payment caused, oldest first. */
export function getPaymentNotices(id: string) {
	return apiFetch<PaymentNotice[]>(path`/payments/${id}/notices`)
}

/** Paid in cash, or into an account nothing watches. */
export function markPaid(id: string) {
	return apiFetch<Payment>(path`/payments/${id}/mark-paid`, {
		method: "POST",
	})
}

/** Manual confirmation of a payment the fallback left ambiguous. */
export function confirmPaid(id: string) {
	return apiFetch<Payment>(path`/payments/${id}/confirm-paid`, {
		method: "POST",
	})
}

/** Sends a NeedsReview payment back to Pending. */
export function dismissReview(id: string) {
	return apiFetch<Payment>(path`/payments/${id}/dismiss-review`, {
		method: "POST",
	})
}
