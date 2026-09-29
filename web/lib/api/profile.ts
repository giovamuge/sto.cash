import "server-only"

import { cache } from "react"

import { ApiError, apiFetch } from "@/lib/api/client"

export type Profile = {
	slug: string
	displayName: string
	message: string | null
	payoutAccountIds: string[]
	isPublished: boolean
	requiresPasscode: boolean
	updatedAt: string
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
