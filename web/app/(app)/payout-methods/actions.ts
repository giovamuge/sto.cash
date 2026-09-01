"use server"

import { revalidatePath } from "next/cache"
import { z } from "zod"

import * as payouts from "@/lib/api/payouts"
import { normalizeIban } from "@/lib/banks/from-iban"

export type MethodState = { error?: string }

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

/**
 * One action for all three kinds: which fields arrive is decided by the form
 * that was rendered, and an absent field is simply undefined. Splitting it per
 * kind would triple the validation for no gain — the API already enforces the
 * two real rules (an IBAN needs a holder, an account needs a method).
 */
export async function createPayoutMethodAction(
	_previous: MethodState,
	formData: FormData,
): Promise<MethodState> {
	const iban = optional(formData.get("iban"))

	const parsed = schema.safeParse({
		// The field displays the IBAN grouped in fours for legibility; the
		// spaces are a rendering detail and must not reach the API.
		iban: iban ? normalizeIban(iban) : undefined,
		displayName:
			optional(formData.get("displayName")) ??
			// Naming the method is busywork when the bank is already known, so
			// an unnamed one falls back to what it plainly is.
			optional(formData.get("bankName")) ??
			optional(formData.get("defaultName")),
		holderName: optional(formData.get("holderName")),
		bic: optional(formData.get("bic")),
		payPalHandle: optional(formData.get("payPalHandle")),
		satispayHandle: optional(formData.get("satispayHandle")),
	})

	if (!parsed.success) {
		return { error: "payoutMethods.invalid" }
	}

	try {
		await payouts.createPayoutAccount(parsed.data)
	} catch {
		return { error: "payoutMethods.invalid" }
	}

	revalidatePath("/payout-methods")
	revalidatePath("/settings")
	return {}
}

export async function setDefaultPayoutMethodAction(
	formData: FormData,
) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payouts.setDefaultPayoutAccount(id)
	revalidatePath("/payout-methods")
	revalidatePath("/settings")
}

export async function deletePayoutMethodAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payouts.deletePayoutAccount(id)
	revalidatePath("/payout-methods")
	revalidatePath("/settings")
}
