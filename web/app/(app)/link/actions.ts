"use server"

import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import * as profiles from "@/lib/api/profile"

export type ProfileState = { error?: string }

export type SlugCheck = { available: boolean; reason: string }

/** Asked while the owner types, so a taken name is known before saving. */
export async function checkSlugAction(
	slug: string,
): Promise<SlugCheck> {
	try {
		const result = await profiles.checkSlug(slug)
		return { available: result.available, reason: result.reason }
	} catch {
		return { available: false, reason: "Unavailable" }
	}
}

const schema = z.object({
	slug: z.string().trim().min(3).max(32),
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

function text(value: FormDataEntryValue | null) {
	const trimmed = typeof value === "string" ? value.trim() : ""
	return trimmed.length > 0 ? trimmed : undefined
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
			error:
				field === "payoutAccountIds"
					? "link.errors.noAccounts"
					: field === "passcode"
						? "link.errors.passcode"
						: "link.errors.invalid",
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

	revalidatePath("/link")
	redirect("/link?saved=1")
}
