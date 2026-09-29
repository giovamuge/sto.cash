"use server"

import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"
import { z } from "zod"

import * as payments from "@/lib/api/payments"
import { parseAmount } from "@/lib/money"

/**
 * Error keys are absolute paths into the message catalogue, so FormError can
 * resolve any of them without the form knowing which namespace a given failure
 * came from.
 *
 * Success is not a state: creating a request redirects to the payment's own
 * page, where the link to send is shown and still there after a refresh.
 */
export type ActionState = {
	error?: string
}

const createSchema = z.object({
	amount: z.number().positive(),
	currency: z.string().trim().length(3),
	expectedPayerIban: z.string().trim().min(1).optional(),
	payoutAccountId: z.string().trim().min(1).optional(),
	payerName: z.string().trim().min(1).max(120).optional(),
	description: z.string().trim().min(1).max(140).optional(),
})

function optional(value: FormDataEntryValue | null) {
	const text = typeof value === "string" ? value.trim() : ""
	return text.length > 0 ? text : undefined
}

export async function createPaymentAction(
	_previous: ActionState,
	formData: FormData,
): Promise<ActionState> {
	const parsed = createSchema.safeParse({
		// Parsed here rather than coerced by zod: `Number("42,50")` is NaN,
		// which would reject an amount the user wrote correctly for their
		// locale. Null falls through to the same "amountPositive" error.
		amount: parseAmount(String(formData.get("amount") ?? "")),
		currency: formData.get("currency"),
		expectedPayerIban: optional(
			formData.get("expectedPayerIban"),
		),
		payoutAccountId: optional(formData.get("payoutAccountId")),
		payerName: optional(formData.get("payerName")),
		description: optional(formData.get("description")),
	})

	if (!parsed.success) {
		const badAmount = parsed.error.issues.some(
			(issue) => issue.path[0] === "amount",
		)
		return {
			error: badAmount
				? "payments.amountPositive"
				: "common.genericError",
		}
	}

	let created
	try {
		created = await payments.createPayment(parsed.data)
	} catch {
		return { error: "common.genericError" }
	}

	revalidatePath("/payments")
	redirect(`/payments/${created.id}?created=1`)
}

export async function confirmPaidAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payments.confirmPaid(id)
	revalidatePath(`/payments/${id}`)
	revalidatePath("/payments")
	revalidatePath("/review")
}

export async function dismissReviewAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payments.dismissReview(id)
	revalidatePath(`/payments/${id}`)
	revalidatePath("/payments")
	revalidatePath("/review")
}
