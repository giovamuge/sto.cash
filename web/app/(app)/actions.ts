"use server"

import { revalidatePath } from "next/cache"
import { cookies } from "next/headers"
import { redirect } from "next/navigation"

import * as auth from "@/lib/api/auth"
import { endSession } from "@/lib/session"
import { routing, type Locale } from "@/i18n/routing"

export async function signOutAction() {
	// Revoke server-side first: dropping only the cookie would leave a live
	// token behind, and revocation is the whole reason the tokens are opaque.
	await auth.signOut().catch(() => undefined)
	await endSession()
	redirect("/signin")
}

/**
 * Deletes the account outright — data, sessions, API keys, Gmail grants —
 * then drops the cookie of a session that no longer exists. Unlike sign-out,
 * a failure is not swallowed: the person must not be told their account is
 * gone when it is not.
 */
export async function deleteAccountAction() {
	await auth.deleteAccount()
	await endSession()
	redirect("/signin?deleted=1")
}

export async function signOutEverywhereAction() {
	await auth.signOutEverywhere().catch(() => undefined)
	await endSession()
	redirect("/signin")
}

export async function setLocaleAction(formData: FormData) {
	const requested = formData.get("locale")

	if (
		typeof requested !== "string" ||
		!routing.locales.includes(requested as Locale)
	) {
		return
	}

	const store = await cookies()
	store.set("NEXT_LOCALE", requested, {
		path: "/",
		maxAge: 365 * 24 * 60 * 60,
		sameSite: "lax",
	})

	revalidatePath("/", "layout")
}
