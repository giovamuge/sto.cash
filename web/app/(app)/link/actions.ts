"use server"

import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import * as profiles from "@/lib/api/profile"
import { text, type FormState } from "@/lib/form"
import { isSlug } from "@/lib/link/slug"
import { revalidateViews } from "@/lib/revalidate"

/** `saved` is shown beside the button that saved, where the owner is looking. */
export type ProfileState = FormState & { saved?: boolean }

export type SlugCheck = { available: boolean; reason: string }

/** Asked while the owner types, so a taken name is known before saving. */
export async function checkSlugAction(
	slug: string,
): Promise<SlugCheck> {
	if (!isSlug(slug)) {
		return { available: false, reason: "Invalid" }
	}

	try {
		const result = await profiles.checkSlug(slug)
		return { available: result.available, reason: result.reason }
	} catch {
		return { available: false, reason: "Unavailable" }
	}
}

const schema = z.object({
	slug: z.string().trim().refine(isSlug),
	displayName: z.string().trim().min(1).max(70),
	message: z.string().trim().max(280).optional(),
	payoutAccountIds: z.array(z.string().min(1)).min(1),
	isPublished: z.boolean(),
	passcodeMode: z.enum(["keep", "set", "remove"]),
	passcode: z
		.string()
		.regex(/^\d{6}$/)
		.optional(),
})

/** The message that names the field that failed, not a generic one. */
function invalidField(field: PropertyKey | undefined) {
	switch (field) {
		case "slug":
			return "link.errors.slug"
		case "displayName":
			return "link.errors.displayName"
		case "message":
			return "link.errors.message"
		case "payoutAccountIds":
			return "link.errors.noAccounts"
		case "passcode":
		case "passcodeMode":
			return "link.errors.passcode"
		default:
			return "link.errors.invalid"
	}
}

/**
 * Saves the whole profile, then the code. Two calls because the code has its
 * own endpoint — it is never read back, so it cannot ride along with fields
 * that are — but one action, so the owner presses one button.
 */
export async function saveProfileAction(
	_previous: ProfileState,
	formData: FormData,
): Promise<ProfileState> {
	const parsed = schema.safeParse({
		slug: formData.get("slug"),
		displayName: formData.get("displayName"),
		message: text(formData.get("message")),
		payoutAccountIds: formData.getAll("account").map(String),
		isPublished: formData.get("isPublished") !== "off",
		passcodeMode: formData.get("passcodeMode") ?? "keep",
		passcode: text(formData.get("passcode")),
	})

	if (!parsed.success) {
		const field = parsed.error.issues[0]?.path[0]
		return {
			error: invalidField(field),
		}
	}

	const { passcodeMode, passcode, message, ...profile } =
		parsed.data
	if (passcodeMode === "set" && !passcode) {
		return { error: "link.errors.passcode" }
	}

	try {
		await profiles.saveProfile({
			...profile,
			message: message ?? null,
		})
		if (passcodeMode !== "keep") {
			await profiles.setProfilePasscode(
				passcodeMode === "set" ? passcode! : null,
			)
		}
	} catch (error) {
		return {
			error:
				error instanceof ApiError && error.isConflict
					? "link.errors.taken"
					: "common.genericError",
		}
	}

	revalidateViews("profile")
	return { saved: true }
}

const AVATAR_TYPES = ["image/jpeg", "image/png"]
const AVATAR_MAX_BYTES = 512 * 1024

/**
 * The profile photo. The browser has already scaled it down; this checks the
 * size and type again because a server action is reachable without the
 * browser, and the API checks the bytes once more.
 */
export async function uploadAvatarAction(
	formData: FormData,
): Promise<FormState> {
	const file = formData.get("avatar")
	if (
		!(file instanceof File) ||
		file.size === 0 ||
		file.size > AVATAR_MAX_BYTES ||
		!AVATAR_TYPES.includes(file.type)
	) {
		return { error: "link.avatar.invalid" }
	}

	try {
		await profiles.setProfileAvatar(
			new Uint8Array(await file.arrayBuffer()),
			file.type,
		)
	} catch (error) {
		return {
			error:
				error instanceof ApiError && error.status === 400
					? "link.avatar.invalid"
					: "link.avatar.failed",
		}
	}

	revalidateViews("profile")
	return {}
}

export async function removeAvatarAction(): Promise<FormState> {
	try {
		await profiles.removeProfileAvatar()
	} catch {
		return { error: "link.avatar.failed" }
	}

	revalidateViews("profile")
	return {}
}
