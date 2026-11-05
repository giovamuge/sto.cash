"use server"

import { z } from "zod"

import { updateProfile } from "@/lib/api/auth"
import { text, type FormState } from "@/lib/form"
import { revalidateViews } from "@/lib/revalidate"

export type UserProfileState = FormState & { saved?: boolean }

/** The callback is called by the server, so only http(s) means anything. */
function isHttpUrl(value: string) {
	try {
		const { protocol } = new URL(value)
		return protocol === "http:" || protocol === "https:"
	} catch {
		return false
	}
}

const schema = z.object({
	displayName: z.string().max(70).nullable(),
	defaultCallbackUrl: z
		.string()
		.max(2048)
		.refine(isHttpUrl)
		.nullable(),
})

/**
 * Both fields are sent every time, including when blank — blank is how the user
 * clears one, and the API reads it the same way. There is deliberately no
 * "unchanged" state to encode.
 */
export async function updateProfileAction(
	_previous: UserProfileState,
	formData: FormData,
): Promise<UserProfileState> {
	const parsed = schema.safeParse({
		displayName: text(formData.get("displayName")) ?? null,
		defaultCallbackUrl:
			text(formData.get("defaultCallbackUrl")) ?? null,
	})

	if (!parsed.success) {
		return {
			error:
				parsed.error.issues[0]?.path[0] === "displayName"
					? "settings.displayNameInvalid"
					: "settings.callbackUrlInvalid",
		}
	}

	try {
		await updateProfile(parsed.data)
	} catch {
		// The one rejection a correct client can still provoke is a callback
		// the API itself refuses, so it is the message worth naming.
		return { error: "settings.callbackUrlInvalid" }
	}

	revalidateViews("settings")
	return { saved: true }
}
