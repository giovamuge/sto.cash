import "server-only"

import { cache } from "react"

import { ApiError, apiFetch, apiFetchBytes } from "@/lib/api/client"

export type Profile = {
	slug: string
	displayName: string
	message: string | null
	payoutAccountIds: string[]
	isPublished: boolean
	requiresPasscode: boolean
	updatedAt: string
	hasAvatar?: boolean
}

export type SaveProfileInput = {
	slug: string
	displayName: string
	message?: string | null
	payoutAccountIds: string[]
	isPublished: boolean
}

/** Null before the owner has set one up — the normal first state, not an error. */
export const getProfile = cache(async (): Promise<Profile | null> => {
	try {
		return await apiFetch<Profile>("/profile")
	} catch (error) {
		if (error instanceof ApiError && error.isNotFound) {
			return null
		}
		throw error
	}
})

export function saveProfile(input: SaveProfileInput) {
	return apiFetch<Profile>("/profile", {
		method: "PUT",
		body: input,
	})
}

/** Six digits to set or replace the code; null removes it. */
export function setProfilePasscode(passcode: string | null) {
	return apiFetch<void>("/profile/passcode", {
		method: "PUT",
		body: { passcode },
	})
}

export function checkSlug(slug: string) {
	return apiFetch<{
		slug: string
		available: boolean
		reason: string
	}>(`/profile/slug-availability?slug=${encodeURIComponent(slug)}`)
}

/** JPEG or PNG bytes; the API checks the bytes, not this type. */
export function setProfileAvatar(data: Uint8Array, type: string) {
	return apiFetch<void>("/profile/avatar", {
		method: "PUT",
		binary: { data, type },
	})
}

export function removeProfileAvatar() {
	return apiFetch<void>("/profile/avatar", { method: "DELETE" })
}

/** The owner's own picture as a data URL, or null when there is none. */
export async function getOwnAvatar(): Promise<string | null> {
	const image = await apiFetchBytes("/profile/avatar")
	return image
		? `data:${image.type};base64,${Buffer.from(image.data).toString("base64")}`
		: null
}
