"use server"

import { redirect } from "next/navigation"
import { z } from "zod"

import { deletePayoutAccountAction } from "@/app/(app)/payout-methods/actions"
import { succeeded } from "@/app/(app)/action-failure"
import { ApiError } from "@/lib/api/client"
import * as sources from "@/lib/api/notification-sources"
import { disableDetection, enableDetection } from "@/lib/api/payouts"
import { findBank } from "@/lib/banks/catalog"
import type { FormState } from "@/lib/form"
import { revalidateViews } from "@/lib/revalidate"

const detectionSchema = z.object({
	account: z.string().min(1),
	mailbox: z.string().min(1),
	bank: z.string().min(1),
})

/**
 * Turns detection on for one account. What the bank sends from is read from
 * the catalog here, never from the form, so no hand-typed value decides which
 * mail is taken for this account's.
 */
export async function enableDetectionAction(
	_previous: FormState,
	formData: FormData,
): Promise<FormState> {
	const parsed = detectionSchema.safeParse({
		account: formData.get("account"),
		mailbox: formData.get("mailbox"),
		bank: formData.get("bank"),
	})
	const bank = parsed.success
		? findBank(parsed.data.bank)
		: undefined
	if (!parsed.success || !bank) {
		return { error: "account.detection.incomplete" }
	}

	try {
		await enableDetection(parsed.data.account, {
			connectedMailboxId: parsed.data.mailbox,
			displayName: bank.name,
			senderPattern: bank.senderPattern,
			contentKeywords: bank.contentKeywords,
			amountLabel: bank.amountLabel,
			ibanLabel: bank.ibanLabel,
			debtorLabel: bank.debtorLabel,
		})
	} catch {
		return { error: "common.genericError" }
	}

	revalidateViews("accounts", "mailboxes")
	return {}
}

/**
 * Removes the account from its own page: the same call as the list used, then
 * back to the list, since this page would no longer find the account.
 */
export async function deleteAccountAndLeaveAction(
	formData: FormData,
): Promise<FormState | void> {
	const result = await deletePayoutAccountAction(formData)
	if (result) {
		return result
	}
	redirect("/payout-methods")
}

export async function disableDetectionAction(
	formData: FormData,
): Promise<FormState | void> {
	const account = formData.get("account")
	if (typeof account !== "string") {
		return
	}

	if (!(await succeeded(disableDetection(account)))) {
		return { error: "common.genericError" }
	}
	revalidateViews("accounts", "mailboxes")
}

const templateSchema = z.object({
	name: z.string().trim().min(1).max(200),
	bodyText: z.string().trim().min(1),
})

export async function createTemplateAction(
	_previous: FormState,
	formData: FormData,
): Promise<FormState> {
	const sourceId = formData.get("sourceId")
	if (typeof sourceId !== "string") {
		return { error: "common.genericError" }
	}

	const parsed = templateSchema.safeParse({
		name: formData.get("name"),
		bodyText: formData.get("bodyText"),
	})

	if (!parsed.success) {
		return { error: "common.genericError" }
	}

	// The API compiles the template and rejects one with no recognizable
	// placeholder, which is the case worth naming for the user.
	try {
		await sources.createTemplate(sourceId, parsed.data)
	} catch (error) {
		return {
			error:
				error instanceof ApiError && error.status === 400
					? "account.templates.noPlaceholder"
					: "common.genericError",
		}
	}

	revalidateViews("accounts")
	return {}
}

export async function deleteTemplateAction(
	formData: FormData,
): Promise<FormState | void> {
	const sourceId = formData.get("sourceId")
	const templateId = formData.get("templateId")

	if (
		typeof sourceId !== "string" ||
		typeof templateId !== "string"
	) {
		return
	}

	if (
		!(await succeeded(
			sources.deleteTemplate(sourceId, templateId),
		))
	) {
		return { error: "common.genericError" }
	}
	revalidateViews("accounts")
}
