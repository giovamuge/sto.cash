import "server-only"

import type { PublicPayee } from "@/lib/api/public"
import { callerHeaders } from "@/lib/api/caller"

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
	hasAvatar?: boolean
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
				headers: {
					...(await callerHeaders()),
					...(accessToken
						? { "X-Profile-Access": accessToken }
						: {}),
				},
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

/**
 * The profile picture as a data URL, read under the same access as the page,
 * or null. Inlined rather than linked: the picture of a page behind a code
 * needs the access header, which an <img> cannot send.
 */
export async function getPublicAvatar(
	slug: string,
	accessToken: string | undefined,
): Promise<string | null> {
	try {
		const response = await fetch(
			`${BASE_URL}/u/${encodeURIComponent(slug)}/avatar`,
			{
				headers: {
					...(await callerHeaders()),
					...(accessToken
						? { "X-Profile-Access": accessToken }
						: {}),
				},
				cache: "no-store",
			},
		)
		if (!response.ok) {
			return null
		}
		const type = response.headers.get("content-type") ?? ""
		if (type !== "image/png" && type !== "image/jpeg") {
			return null
		}
		const bytes = Buffer.from(await response.arrayBuffer())
		return `data:${type};base64,${bytes.toString("base64")}`
	} catch {
		return null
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
				headers: {
					...(await callerHeaders()),
					"Content-Type": "application/json",
				},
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
