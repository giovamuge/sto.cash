"use server"

import { revalidatePath } from "next/cache"
import { z } from "zod"

import * as payouts from "@/lib/api/payouts"

export type PayoutState = { error?: string }

const schema = z.object({
	displayName: z.string().trim().min(1).max(200),
	iban: z.string().trim().min(1).optional(),
	holderName: z.string().trim().min(1).optional(),
	bic: z.string().trim().min(1).optional(),
	payPalHandle: z.string().trim().min(1).optional(),
	satispayHandle: z.string().trim().min(1).optional(),
})

function optional(value: FormDataEntryValue | null) {
	const text = typeof value === "string" ? value.trim() : ""
	return text.length > 0 ? text : undefined
}

export async function createPayoutAccountAction(
	_previous: PayoutState,
	formData: FormData,
): Promise<PayoutState> {
	const parsed = schema.safeParse({
		displayName: formData.get("displayName"),
		iban: optional(formData.get("iban")),
		holderName: optional(formData.get("holderName")),
		bic: optional(formData.get("bic")),
		payPalHandle: optional(formData.get("payPalHandle")),
		satispayHandle: optional(formData.get("satispayHandle")),
	})

	if (!parsed.success) {
		return { error: "invalid" }
	}

	// The API is the authority on the two rules that matter — an IBAN needs a
	// holder name, and an account needs at least one method — so its refusal
	// is surfaced rather than duplicated here where it could drift.
	try {
		await payouts.createPayoutAccount(parsed.data)
	} catch {
		return { error: "invalid" }
	}

	revalidatePath("/settings")
	return {}
}

export async function setDefaultPayoutAccountAction(
	formData: FormData,
) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payouts.setDefaultPayoutAccount(id)
	revalidatePath("/settings")
}

export async function deletePayoutAccountAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payouts.deletePayoutAccount(id)
	revalidatePath("/settings")
}
