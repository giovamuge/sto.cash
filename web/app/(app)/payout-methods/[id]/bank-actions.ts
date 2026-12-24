"use server"

import { redirect } from "next/navigation"
import { z } from "zod"

import { succeeded } from "@/app/(app)/action-failure"
import { ApiError } from "@/lib/api/client"
import {
	authorizeBank,
	disconnectBank,
} from "@/lib/api/bank-connections"
import type { FormState } from "@/lib/form"
import { revalidateViews } from "@/lib/revalidate"

const connectSchema = z.object({
	account: z.string().uuid(),
	institution: z.string().trim().min(1).max(200),
	country: z.string().regex(/^[A-Z]{2}$/),
})

/**
 * Sends the owner to their bank's consent screen; the bank sends them back to
 * /banks/callback, and from there to this account's page.
 */
export async function connectBankAction(
	_previous: FormState,
	formData: FormData,
): Promise<FormState> {
	const parsed = connectSchema.safeParse({
		account: formData.get("account"),
		institution: formData.get("institution"),
		country: formData.get("country"),
	})
	if (!parsed.success) {
		return { error: "account.bankFeed.incomplete" }
	}

	let url: string
	try {
		;({ url } = await authorizeBank({
			institution: parsed.data.institution,
			country: parsed.data.country,
			returnUrl: `/payout-methods/${parsed.data.account}`,
		}))
	} catch (error) {
		return {
			error:
				error instanceof ApiError && error.isPlanLimit
					? "common.planLimit"
					: "common.genericError",
		}
	}
	redirect(url)
}

export async function disconnectBankAction(
	formData: FormData,
): Promise<FormState | void> {
	const id = formData.get("connection")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(disconnectBank(id)))) {
		return { error: "common.genericError" }
	}
	revalidateViews("accounts")
}
