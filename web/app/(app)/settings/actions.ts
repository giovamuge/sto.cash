"use server"

import { revalidatePath } from "next/cache"
import { z } from "zod"

import type { FormState } from "@/lib/form"
import * as apiKeys from "@/lib/api/api-keys"

/**
 * Creating a key is the one action whose result must survive the round trip:
 * the secret is returned once and never again, so it comes back in the action
 * state and the page shows it until the next render.
 */
export type KeyState = FormState & { secret?: string }

const createSchema = z.object({
	name: z.string().trim().min(1).max(200),
})

export async function createApiKeyAction(
	_previous: KeyState,
	formData: FormData,
): Promise<KeyState> {
	const parsed = createSchema.safeParse({
		name: formData.get("name"),
	})

	if (!parsed.success) {
		return { error: "common.genericError" }
	}

	try {
		const issued = await apiKeys.createApiKey({
			name: parsed.data.name,
		})
		revalidatePath("/settings")
		return { secret: issued.secret }
	} catch {
		return { error: "common.genericError" }
	}
}

export async function revokeApiKeyAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await apiKeys.revokeApiKey(id)
	revalidatePath("/settings")
}
