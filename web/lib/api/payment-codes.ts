import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import { path } from "@/lib/api/url"

export type CodeAvailability =
	"Available" | "Inactive" | "Expired" | "SoldOut"

/** One kind of order, priced by its owner; its link is /{slug}/{code}. */
export type PaymentCode = {
	id: string
	code: string
	title: string
	amount: number
	currency: string
	payoutAccountId: string | null
	maxQuantity: number
	validUntil: string | null
	maxPayments: number | null
	issuedCount: number
	isActive: boolean
	availability: CodeAvailability
	createdAt: string
	updatedAt: string
}

export type SavePaymentCodeInput = {
	code: string
	title: string
	amount: number
	currency: string
	payoutAccountId: string | null
	maxQuantity: number
	validUntil: string | null
	maxPayments: number | null
	isActive: boolean
}

export const listPaymentCodes = cache(() =>
	apiFetch<PaymentCode[]>("/payment-codes"),
)

export function getPaymentCode(id: string) {
	return apiFetch<PaymentCode>(path`/payment-codes/${id}`)
}

export function createPaymentCode(input: SavePaymentCodeInput) {
	return apiFetch<PaymentCode>("/payment-codes", {
		method: "POST",
		body: input,
	})
}

export function updatePaymentCode(
	id: string,
	input: SavePaymentCodeInput,
) {
	return apiFetch<PaymentCode>(path`/payment-codes/${id}`, {
		method: "PUT",
		body: input,
	})
}
