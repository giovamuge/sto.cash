"use server"

import { revalidatePath } from "next/cache"
import { z } from "zod"

import { disconnectDirect } from "@/lib/api/connected-mailboxes"
import * as sources from "@/lib/api/notification-sources"

export type ActionState = { error?: string }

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

/** Deletes the stored app password; from then on the inbox is not read. */
export async function disconnectDirectAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await disconnectDirect(id).catch(() => undefined)
	revalidatePath("/banks")
}
