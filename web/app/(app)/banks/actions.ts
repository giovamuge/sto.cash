"use server"

import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"
import { z } from "zod"

import * as sources from "@/lib/api/notification-sources"

export type ActionState = { error?: string }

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

/**
 * Takes a bank off its email. The owner's own filter keeps forwarding its
 * mail, which then matches no bank — the confirmation said to delete it.
 */
export async function removeBankAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await sources.deleteNotificationSource(id).catch(() => undefined)
	revalidatePath("/email")
	revalidatePath("/banks")
	redirect("/banks")
}
