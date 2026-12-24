"use server"

import { redirect } from "next/navigation"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import * as codes from "@/lib/api/payment-codes"
import { text, type FormState } from "@/lib/form"
import { revalidateViews } from "@/lib/revalidate"

export type CodeFormState = FormState & {
	field?: CodeField
	saved?: boolean
}

type CodeField =
	| "code"
	| "title"
	| "amount"
	| "currency"
	| "maxQuantity"
	| "validUntil"
	| "maxPayments"

const schema = z.object({
	code: z
		.string()
		.trim()
		.regex(/^[A-Za-z0-9]{3,20}$/)
		.refine((value) => value.toUpperCase() !== "AVATAR"),
	title: z.string().trim().min(1).max(140),
	amount: z.coerce.number().positive().max(1_000_000),
	currency: z
		.string()
		.trim()
		.regex(/^[A-Za-z]{3}$/),
	payoutAccountId: z.string().optional(),
	maxQuantity: z.coerce.number().int().min(1).max(99),
	validUntil: z
		.string()
		.regex(/^\d{4}-\d{2}-\d{2}$/)
		.optional(),
	maxPayments: z.coerce.number().int().min(1).optional(),
	isActive: z.boolean(),
})

/**
 * Creates a code, or replaces everything on one. The end date is a day: the
 * link stops at the end of it, in UTC, which is what "valid until" reads as.
 */
export async function saveCodeAction(
	id: string | null,
	_previous: CodeFormState,
	formData: FormData,
): Promise<CodeFormState> {
	const parsed = schema.safeParse({
		code: formData.get("code"),
		title: formData.get("title"),
		amount: text(formData.get("amount"))?.replace(",", "."),
		currency: text(formData.get("currency")) ?? "EUR",
		payoutAccountId: text(formData.get("payoutAccountId")),
		maxQuantity: text(formData.get("maxQuantity")) ?? 1,
		validUntil: text(formData.get("validUntil")),
		maxPayments: text(formData.get("maxPayments")),
		isActive: formData.get("isActive") !== "off",
	})

	if (!parsed.success) {
		const field = parsed.error.issues[0]?.path[0] as CodeField
		return { error: `codes.errors.${field}`, field }
	}

	const { validUntil, ...input } = parsed.data
	const payload = {
		...input,
		code: input.code.toUpperCase(),
		currency: input.currency.toUpperCase(),
		payoutAccountId: input.payoutAccountId ?? null,
		maxPayments: input.maxPayments ?? null,
		validUntil: validUntil ? `${validUntil}T23:59:59Z` : null,
	}

	let savedId = id
	try {
		const saved = id
			? await codes.updatePaymentCode(id, payload)
			: await codes.createPaymentCode(payload)
		savedId = saved.id
	} catch (error) {
		return {
			error:
				error instanceof ApiError && error.status === 400
					? "codes.errors.taken"
					: "common.genericError",
			field: "code",
		}
	}

	revalidateViews("codes")
	if (!id) {
		redirect(`/link/codes/${savedId}`)
	}
	return { saved: true }
}
