"use server"

import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"
import { z } from "zod"

import { connectMailbox } from "@/lib/api/connected-mailboxes"
import * as sources from "@/lib/api/notification-sources"

export type ActionState = { error?: string }

const createSchema = z.object({
	displayName: z.string().trim().min(1).max(200),
	senderPattern: z.string().trim().min(1).max(200),
	mailboxAddress: z.string().trim().email(),
	filterFormat: z.enum(["Gmail", "Sieve", "Manual"]),
	contentKeywords: z.array(z.string().trim().min(1)).optional(),
	amountLabel: z.string().trim().min(1).optional(),
	ibanLabel: z.string().trim().min(1).optional(),
	debtorLabel: z.string().trim().min(1).optional(),
	payoutAccountId: z.string().trim().min(1).optional(),
})

function optional(value: FormDataEntryValue | null) {
	const text = typeof value === "string" ? value.trim() : ""
	return text.length > 0 ? text : undefined
}

/** The form takes keywords one per line — the shape people actually type. */
function lines(value: FormDataEntryValue | null) {
	const text = typeof value === "string" ? value : ""
	const parsed = text
		.split("\n")
		.map((line) => line.trim())
		.filter((line) => line.length > 0)

	return parsed.length > 0 ? parsed : undefined
}

export async function createBankAction(
	_previous: ActionState,
	formData: FormData,
): Promise<ActionState> {
	const parsed = createSchema.safeParse({
		displayName: formData.get("displayName"),
		senderPattern: formData.get("senderPattern"),
		mailboxAddress: formData.get("mailboxAddress"),
		filterFormat: formData.get("filterFormat"),
		contentKeywords: lines(formData.get("contentKeywords")),
		amountLabel: optional(formData.get("amountLabel")),
		ibanLabel: optional(formData.get("ibanLabel")),
		debtorLabel: optional(formData.get("debtorLabel")),
		payoutAccountId: optional(formData.get("payoutAccountId")),
	})

	if (!parsed.success) {
		return { error: "common.genericError" }
	}

	const { mailboxAddress, ...source } = parsed.data

	let created
	try {
		// The mailbox owns the ingest address the filter forwards to, and one
		// already registered is returned rather than duplicated — so a user
		// adding their second bank from the same inbox reuses the address they
		// have already verified with Google.
		const mailbox = await connectMailbox({
			address: mailboxAddress,
			provider: source.filterFormat,
		})

		created = await sources.createNotificationSource({
			...source,
			connectedMailboxId: mailbox.id,
		})
	} catch {
		return { error: "common.genericError" }
	}

	// The account page shows which senders watch each account, so it is stale
	// the moment one is registered against it.
	revalidatePath("/payout-methods")
	redirect(`/banks/${created.id}`)
}

/**
 * The last onboarding step, and the retry for it. The probe is not sent when
 * the source is created — at that point the user has not imported the filter
 * yet, so it could not come back.
 */
export async function sendSourceProbeAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await sources.sendSourceProbe(id).catch(() => undefined)
	revalidatePath(`/banks/${id}`)
}

const templateSchema = z.object({
	name: z.string().trim().min(1).max(200),
	bodyText: z.string().trim().min(1),
})

export async function createTemplateAction(
	_previous: ActionState,
	formData: FormData,
): Promise<ActionState> {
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
	} catch {
		return { error: "banks.templates.noPlaceholder" }
	}

	revalidatePath(`/banks/${sourceId}`)
	return {}
}

export async function deleteTemplateAction(formData: FormData) {
	const sourceId = formData.get("sourceId")
	const templateId = formData.get("templateId")

	if (
		typeof sourceId !== "string" ||
		typeof templateId !== "string"
	) {
		return
	}

	await sources.deleteTemplate(sourceId, templateId)
	revalidatePath(`/banks/${sourceId}`)
}
