"use server"

import { cookies } from "next/headers"
import { notFound, redirect } from "next/navigation"

import {
	profileCookieName,
	unlockProfile,
} from "@/lib/api/public-profile"
import { isSlug } from "@/lib/link/slug"

export type UnlockState = {
	error?: "invalid" | "wrong" | "locked" | "unavailable"
}

/**
 * Trades a typed code for the access token, kept in an httpOnly cookie scoped
 * to this one profile's path. The token never appears in a URL, where it
 * would end up in history, in logs and in whatever the visitor shares next.
 */
export async function unlockAction(
	slug: string,
	_previous: UnlockState,
	formData: FormData,
): Promise<UnlockState> {
	// The slug becomes a cookie path and a URL, so one that cannot name a
	// profile is a page that does not exist, not a request to forward.
	if (!isSlug(slug)) {
		notFound()
	}

	const passcode = String(formData.get("passcode") ?? "").replace(
		/\D/g,
		"",
	)
	if (!/^\d{6}$/.test(passcode)) {
		return { error: "invalid" }
	}

	const result = await unlockProfile(slug, passcode)

	if (result.kind !== "ok") {
		return { error: result.kind }
	}

	const store = await cookies()
	store.set(profileCookieName(slug), result.token, {
		httpOnly: true,
		secure: process.env.NODE_ENV === "production",
		sameSite: "lax",
		path: `/${slug}`,
		expires: new Date(result.expiresAt),
	})

	redirect(`/${slug}`)
}
