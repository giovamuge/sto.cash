import "server-only"

import { cache } from "react"

import { apiFetch, apiFetchPage } from "@/lib/api/client"
import { PAGE_SIZE, pageQuery } from "@/lib/api/paging"
import { path } from "@/lib/api/url"
import type {
	CreatePaymentInput,
	Payment,
	PaymentStatus,
} from "@/lib/api/types"

const readPayments = cache(
	(status: PaymentStatus | "", cursor: string, limit: number) =>
		apiFetchPage<Payment>(
			"/payments" +
				pageQuery(
					{ status: status || undefined },
					cursor,
					limit,
				),
		),
)

/**
 * One page of the owner's payments, newest first; the next one starts at
 * `next`. Deduplicated per request: `cache` keys on primitives, so this
 * normalises its arguments and the same page is one call however it is asked
 * for.
 */
export function listPayments({
	status,
	cursor,
	limit,
}: { status?: PaymentStatus; cursor?: string; limit?: number } = {}) {
	return readPayments(
		status ?? "",
		cursor ?? "",
		limit ?? PAGE_SIZE,
	)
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
