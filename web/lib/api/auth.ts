import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import type { SignInResponse, User } from "@/lib/api/types"

export function register(input: {
	email: string
	password: string
	displayName?: string | null
}) {
	return apiFetch<User>("/auth/register", {
		method: "POST",
		body: input,
		anonymous: true,
	})
}

export function signIn(input: { email: string; password: string }) {
	return apiFetch<SignInResponse>("/auth/sign-in", {
		method: "POST",
		body: input,
		anonymous: true,
	})
}

export function signOut() {
	return apiFetch<void>("/auth/sign-out", { method: "POST" })
}

/**
 * Deletes the account and everything it owns. Only a session may do it — the
 * API refuses an API key — and there is no undo.
 */
export function deleteAccount() {
	return apiFetch<void>("/auth/me", { method: "DELETE" })
}

export function signOutEverywhere() {
	return apiFetch<{ revoked: number }>(
		"/auth/sign-out-everywhere",
		{
			method: "POST",
		},
	)
}

/**
 * Deduplicated per request: the layout reads it to guard the session and
 * pages read it again for the user's name, and neither should cost a second
 * round trip.
 */
export const me = cache(() => apiFetch<User>("/auth/me"))

export function updateProfile(input: {
	displayName: string | null
	defaultCallbackUrl: string | null
}) {
	return apiFetch<User>("/auth/me", { method: "PUT", body: input })
}

/**
 * Always accepted, whether or not the address exists — the API refuses to
 * confirm which addresses are registered, and the UI must not undo that by
 * showing a different message.
 */
export function resendVerification(email: string) {
	return apiFetch<void>("/auth/resend-verification", {
		method: "POST",
		body: { email },
		anonymous: true,
	})
}

/**
 * Always accepted, whether or not the address has an account — the same
 * silence as resendVerification, for the same reason.
 */
export function forgotPassword(email: string) {
	return apiFetch<void>("/auth/forgot-password", {
		method: "POST",
		body: { email },
		anonymous: true,
	})
}

/** Chooses the new password with the emailed token; ends every session. */
export function resetPassword(input: {
	token: string
	password: string
}) {
	return apiFetch<void>("/auth/reset-password", {
		method: "POST",
		body: input,
		anonymous: true,
	})
}

export function verifyEmail(token: string) {
	return apiFetch<{ status: string; message: string }>(
		`/auth/verify-email?token=${encodeURIComponent(token)}`,
		{ anonymous: true },
	)
}

/** Which external providers this deployment actually offers. */
export function availableProviders() {
	return apiFetch<string[]>("/auth/providers", { anonymous: true })
}
