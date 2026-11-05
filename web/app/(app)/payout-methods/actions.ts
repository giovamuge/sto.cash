"use server"

import { z } from "zod"

import { succeeded } from "@/app/(app)/action-failure"
import { ApiError } from "@/lib/api/client"
import * as payouts from "@/lib/api/payouts"
import { bankFromIban } from "@/lib/banks/from-iban"
import { normalizeIban } from "@/lib/banks/iban"
import { text, type FormState } from "@/lib/form"
import { handleFromInput } from "@/lib/payouts/detect"
import { revalidateViews } from "@/lib/revalidate"

/**
 * `saved` is a counter rather than a flag: a form that saves twice in a row
 * must see the second save as a change too, or it would not close itself.
 */
export type AccountFormState = FormState & { saved?: number }

const schema = z.object({
	displayName: z.string().trim().min(1).max(200),
	iban: z.string().trim().min(1).optional(),
	holderName: z.string().trim().min(1).max(70).optional(),
	bic: z.string().trim().min(1).max(11).optional(),
	payPalHandle: z.string().trim().min(1).max(100).optional(),
	satispayHandle: z.string().trim().min(1).max(100).optional(),
	revolutHandle: z.string().trim().min(1).max(100).optional(),
})

function handle(value: FormDataEntryValue | null) {
	const pasted = text(value)
	return pasted ? handleFromInput(pasted) : undefined
}

/**
 * Which fields arrive is decided by the form that was rendered, and an absent
 * field is simply undefined. The API enforces the real rules — an IBAN needs a
 * holder and valid check digits, an account needs a method — so this only
 * shapes the input.
 */
function parse(formData: FormData) {
	const iban = text(formData.get("iban"))

	return schema.safeParse({
		// The field displays the IBAN grouped in fours for legibility; the
		// spaces are a rendering detail and must not reach the API.
		iban: iban ? normalizeIban(iban) : undefined,
		displayName:
			text(formData.get("displayName")) ??
			// Naming the method is busywork when the bank is already known, so
			// an unnamed one falls back to what it plainly is.
			(iban ? bankFromIban(iban)?.name : undefined) ??
			text(formData.get("defaultName")),
		holderName: text(formData.get("holderName")),
		bic: text(formData.get("bic")),
		payPalHandle: handle(formData.get("payPalHandle")),
		satispayHandle: handle(formData.get("satispayHandle")),
		revolutHandle: handle(formData.get("revolutHandle")),
	})
}

export async function savePayoutAccountAction(
	previous: AccountFormState,
	formData: FormData,
): Promise<AccountFormState> {
	const parsed = parse(formData)
	if (!parsed.success) {
		return { error: "payoutMethods.invalid" }
	}

	const id = text(formData.get("id"))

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

	revalidateViews("accounts")
	return { saved: (previous.saved ?? 0) + 1 }
}

export async function setDefaultPayoutAccountAction(
	formData: FormData,
): Promise<FormState | void> {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(payouts.setDefaultPayoutAccount(id)))) {
		return { error: "common.genericError" }
	}
	revalidateViews("accounts")
}

export async function deletePayoutAccountAction(
	formData: FormData,
): Promise<FormState | void> {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(payouts.deletePayoutAccount(id)))) {
		return { error: "common.genericError" }
	}
	revalidateViews("accounts")
}
