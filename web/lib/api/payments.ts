import "server-only"

import { apiFetch } from "@/lib/api/client"
import type {
	CreatePaymentInput,
	Payment,
	PaymentStatus,
} from "@/lib/api/types"

export function listPayments(status?: PaymentStatus) {
	const query = status ? `?status=${status}` : ""
	return apiFetch<Payment[]>(`/payments${query}`)
}

export function getPayment(id: string) {
	return apiFetch<Payment>(`/payments/${id}`)
}

export type PaymentLinkEvent = {
	kind: "Opened" | "MethodSelected" | "TokenCopied"
	method: "SepaTransfer" | "PayPal" | "Satispay" | null
	occurredAt: string
}

/** Newest first, as the API returns it. */
export function getPaymentActivity(id: string) {
	return apiFetch<PaymentLinkEvent[]>(`/payments/${id}/activity`)
}

export function createPayment(input: CreatePaymentInput) {
	return apiFetch<Payment>("/payments", {
		method: "POST",
		body: input,
	})
}

/** Manual confirmation of a payment the fallback left ambiguous. */
export function confirmPaid(id: string) {
	return apiFetch<Payment>(`/payments/${id}/confirm-paid`, {
		method: "POST",
	})
}

/** Sends a NeedsReview payment back to Pending. */
export function dismissReview(id: string) {
	return apiFetch<Payment>(`/payments/${id}/dismiss-review`, {
		method: "POST",
	})
}
