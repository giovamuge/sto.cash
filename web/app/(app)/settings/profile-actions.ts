"use server"

import { revalidatePath } from "next/cache"

import { updateProfile } from "@/lib/api/auth"
import { text, type FormState } from "@/lib/form"

export type UserProfileState = FormState & { saved?: boolean }

/**
 * Both fields are sent every time, including when blank — blank is how the user
 * clears one, and the API reads it the same way. There is deliberately no
 * "unchanged" state to encode.
 */
export async function updateProfileAction(
	_previous: UserProfileState,
	formData: FormData,
): Promise<UserProfileState> {
	try {
		await updateProfile({
			displayName: text(formData.get("displayName")) ?? null,
			defaultCallbackUrl:
				text(formData.get("defaultCallbackUrl")) ?? null,
		})
	} catch {
		// The one rejection a correct client can provoke is a malformed
		// callback URL, so it is the message worth naming.
		return { error: "settings.callbackUrlInvalid" }
	}

	revalidatePath("/settings")
	return { saved: true }
}
