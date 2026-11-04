"use server"

import { revalidatePath } from "next/cache"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import * as payouts from "@/lib/api/payouts"
import { bankFromIban } from "@/lib/banks/from-iban"
import { normalizeIban } from "@/lib/banks/iban"
import { handleFromInput } from "@/lib/payouts/detect"

/**
 * `saved` is a counter rather than a flag: a form that saves twice in a row
 * must see the second save as a change too, or it would not close itself.
 */
export type MethodState = { error?: string; saved?: number }

const schema = z.object({
	displayName: z.string().trim().min(1).max(200),
	iban: z.string().trim().min(1).optional(),
	holderName: z.string().trim().min(1).max(70).optional(),
	bic: z.string().trim().min(1).max(11).optional(),
	payPalHandle: z.string().trim().min(1).max(100).optional(),
	satispayHandle: z.string().trim().min(1).max(100).optional(),
	revolutHandle: z.string().trim().min(1).max(100).optional(),
})

function optional(value: FormDataEntryValue | null) {
	const text = typeof value === "string" ? value.trim() : ""
	return text.length > 0 ? text : undefined
}

function handle(value: FormDataEntryValue | null) {
	const text = optional(value)
	return text ? handleFromInput(text) : undefined
}

/**
 * Which fields arrive is decided by the form that was rendered, and an absent
 * field is simply undefined. The API enforces the real rules — an IBAN needs a
 * holder and valid check digits, an account needs a method — so this only
 * shapes the input.
 */
function parse(formData: FormData) {
	const iban = optional(formData.get("iban"))

	return schema.safeParse({
		// The field displays the IBAN grouped in fours for legibility; the
		// spaces are a rendering detail and must not reach the API.
		iban: iban ? normalizeIban(iban) : undefined,
		displayName:
			optional(formData.get("displayName")) ??
			// Naming the method is busywork when the bank is already known, so
			// an unnamed one falls back to what it plainly is.
			(iban ? bankFromIban(iban)?.name : undefined) ??
			optional(formData.get("defaultName")),
		holderName: optional(formData.get("holderName")),
		bic: optional(formData.get("bic")),
		payPalHandle: handle(formData.get("payPalHandle")),
		satispayHandle: handle(formData.get("satispayHandle")),
		revolutHandle: handle(formData.get("revolutHandle")),
	})
}

function revalidate() {
	revalidatePath("/payout-methods")
	revalidatePath("/settings")
	// The layout covers /payments/new, which offers the first account inline.
	revalidatePath("/payments", "layout")
}

export async function savePayoutMethodAction(
	previous: MethodState,
	formData: FormData,
): Promise<MethodState> {
	const parsed = parse(formData)
	if (!parsed.success) {
		return { error: "payoutMethods.invalid" }
	}

	const id = optional(formData.get("id"))

	try {
		if (id) {
			await payouts.updatePayoutAccount(id, parsed.data)
		} else {
			await payouts.createPayoutAccount(parsed.data)
		}
	} catch (error) {
		return {
			error:
				error instanceof ApiError && error.isEmailNotVerified
					? "common.verifyEmailRequired"
					: "payoutMethods.invalid",
		}
	}

	revalidate()
	return { saved: (previous.saved ?? 0) + 1 }
}

export async function setDefaultPayoutMethodAction(
	formData: FormData,
) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payouts.setDefaultPayoutAccount(id)
	revalidate()
}

export async function deletePayoutMethodAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payouts.deletePayoutAccount(id)
	revalidate()
}
