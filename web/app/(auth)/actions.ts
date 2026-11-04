"use server"

import { redirect } from "next/navigation"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import * as auth from "@/lib/api/auth"
import { safeRedirectPath } from "@/lib/safe-redirect"
import { startSession } from "@/lib/session"

/**
 * Server Actions for the credential flows.
 *
 * Validation runs here, on the server, even though the browser also validates:
 * the client check is a convenience, this one is the rule. Every failure comes
 * back as a message key rather than a sentence, so the page renders it in the
 * user's own language.
 */

export type AuthState = { error?: string }

const signInSchema = z.object({
	email: z.string().trim().min(1).email(),
	password: z.string().min(1),
})

const signUpSchema = z.object({
	email: z.string().trim().min(1).email(),
	password: z.string().min(8),
	displayName: z.string().trim().max(200).optional(),
})

export async function signInAction(
	_previous: AuthState,
	formData: FormData,
): Promise<AuthState> {
	const parsed = signInSchema.safeParse({
		email: formData.get("email"),
		password: formData.get("password"),
	})

	if (!parsed.success) {
		return { error: "auth.signIn.failed" }
	}

	try {
		const result = await auth.signIn(parsed.data)
		await startSession(result.token)
	} catch (error) {
		if (error instanceof ApiError && error.isUnauthorized) {
			return { error: "auth.signIn.failed" }
		}
		return { error: "common.genericError" }
	}

	// Outside the try: redirect() signals by throwing, and catching it here
	// would turn a successful sign-in into a generic error.
	redirect(safeRedirectPath(formData.get("next")))
}

export async function signUpAction(
	_previous: AuthState,
	formData: FormData,
): Promise<AuthState> {
	const parsed = signUpSchema.safeParse({
		email: formData.get("email"),
		password: formData.get("password"),
		displayName: formData.get("displayName") || undefined,
	})

	if (!parsed.success) {
		const tooShort = parsed.error.issues.some(
			(issue) => issue.path[0] === "password",
		)
		return {
			error: tooShort
				? "auth.signUp.passwordTooWeak"
				: "common.genericError",
		}
	}

	try {
		await auth.register(parsed.data)
		// Registration does not sign you in; the API has no such side effect
		// and inventing one here would hide the email-verification step.
		const result = await auth.signIn({
			email: parsed.data.email,
			password: parsed.data.password,
		})
		await startSession(result.token)
	} catch (error) {
		if (error instanceof ApiError && error.isConflict) {
			return { error: "auth.signUp.emailTaken" }
		}
		return { error: "common.genericError" }
	}

	redirect("/verify-email")
}

/**
 * Sends the link again to the signed-in account's own address. The address
 * used to come from a hidden field nothing ever filled, so the button sent
 * nothing; it never travels in the URL either. Without a session there is no
 * address to send to, so the owner signs in first and comes back here.
 */
export async function resendVerificationAction() {
	let email: string
	try {
		email = (await auth.me()).email
	} catch {
		redirect("/signin?next=/verify-email")
	}

	await auth.resendVerification(email)
	redirect("/verify-email?resent=1")
}
