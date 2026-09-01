"use server"

import { revalidatePath } from "next/cache"

import { updateProfile } from "@/lib/api/auth"

export type ProfileState = { error?: string; saved?: boolean }

function optional(value: FormDataEntryValue | null) {
	const text = typeof value === "string" ? value.trim() : ""
	return text.length > 0 ? text : null
}

/**
 * Both fields are sent every time, including when blank — blank is how the user
 * clears one, and the API reads it the same way. There is deliberately no
 * "unchanged" state to encode.
 */
export async function updateProfileAction(
	_previous: ProfileState,
	formData: FormData,
): Promise<ProfileState> {
	try {
		await updateProfile({
			displayName: optional(formData.get("displayName")),
			defaultCallbackUrl: optional(
				formData.get("defaultCallbackUrl"),
			),
		})
	} catch {
		// The one rejection a correct client can provoke is a malformed
		// callback URL, so it is the message worth naming.
		return { error: "settings.callbackUrlInvalid" }
	}

	revalidatePath("/settings")
	return { saved: true }
}
