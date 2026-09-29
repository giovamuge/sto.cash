import "server-only"

import type { PublicPayee } from "@/lib/api/public"

/**
 * A visitor's view of sto.cash/{slug}. Fetched without the authenticated
 * client for the same reason as the payment link: the visitor has no session
 * and must never be sent one by accident.
 */
export type PublicProfile = {
	slug: string
	displayName: string
	message: string | null
	methods: PublicPayee[]
}

export type PublicProfileResult =
	| { kind: "found"; profile: PublicProfile }
	| { kind: "locked" }
	| { kind: "notFound" }
	| { kind: "unavailable" }

export type UnlockResult =
	| { kind: "ok"; token: string; expiresAt: string }
	| { kind: "wrong" }
	| { kind: "locked" }
	| { kind: "unavailable" }

const BASE_URL =
	process.env.STOCASH_API_URL ?? "http://localhost:5145"

export async function getPublicProfile(
	slug: string,
	accessToken: string | undefined,
): Promise<PublicProfileResult> {
	let response: Response
	try {
		response = await fetch(
			`${BASE_URL}/u/${encodeURIComponent(slug)}`,
			{
				headers: accessToken
					? { "X-Profile-Access": accessToken }
					: {},
				cache: "no-store",
			},
		)
	} catch {
		return { kind: "unavailable" }
	}

	if (response.status === 401) {
		return { kind: "locked" }
	}

	if (!response.ok) {
		return { kind: "notFound" }
	}

	return {
		kind: "found",
		profile: (await response.json()) as PublicProfile,
	}
}

export async function unlockProfile(
	slug: string,
	passcode: string,
): Promise<UnlockResult> {
	let response: Response
	try {
		response = await fetch(
			`${BASE_URL}/u/${encodeURIComponent(slug)}/unlock`,
			{
				method: "POST",
				headers: { "Content-Type": "application/json" },
				body: JSON.stringify({ passcode }),
				cache: "no-store",
			},
		)
	} catch {
		return { kind: "unavailable" }
	}

	if (response.ok) {
		const body = (await response.json()) as {
			accessToken: string
			expiresAt: string
		}
		return {
			kind: "ok",
			token: body.accessToken,
			expiresAt: body.expiresAt,
		}
	}

	// 423 is the profile's own lockout, 429 the per-caller limit: to the
	// visitor both mean "wait", and saying which would only help a guesser.
	return response.status === 423 || response.status === 429
		? { kind: "locked" }
		: { kind: "wrong" }
}

/** One cookie per profile, scoped to its own path, so links never share access. */
export function profileCookieName(slug: string): string {
	return `stocash_profile_${slug}`
}
