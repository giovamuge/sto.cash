import "server-only"

import type { PublicPayee } from "@/lib/api/public"
import { callerHeaders } from "@/lib/api/caller"
import { apiUrl, path } from "@/lib/api/url"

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

/** The visitor's address for the API's limits, and the code they unlocked with. */
async function visitorHeaders(
	accessToken: string | undefined,
): Promise<Record<string, string>> {
	return {
		...(await callerHeaders()),
		...(accessToken ? { "X-Profile-Access": accessToken } : {}),
	}
}

export async function getPublicProfile(
	slug: string,
	accessToken: string | undefined,
): Promise<PublicProfileResult> {
	let response: Response
	try {
		response = await fetch(apiUrl(path`/u/${slug}`), {
			headers: await visitorHeaders(accessToken),
			cache: "no-store",
		})
	} catch {
		return { kind: "unavailable" }
	}

	if (response.status === 401) {
		return { kind: "locked" }
	}

	if (!response.ok) {
		return response.status === 404
			? { kind: "notFound" }
			: { kind: "unavailable" }
	}

	return {
		kind: "found",
		profile: (await response.json()) as PublicProfile,
	}
}

/**
 * The profile picture, read under the same access as the page, or null. Served
 * by a route of our own rather than inlined: the picture of a page behind a
 * code needs the access header, which an <img> cannot send, and inlined bytes
 * would travel in the HTML on every render.
 */
export async function getPublicAvatar(
	slug: string,
	accessToken: string | undefined,
): Promise<{
	data: Uint8Array
	type: "image/png" | "image/jpeg"
} | null> {
	try {
		const response = await fetch(
			apiUrl(path`/u/${slug}/avatar`),
			{
				headers: await visitorHeaders(accessToken),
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
		return {
			data: new Uint8Array(await response.arrayBuffer()),
			type,
		}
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
		response = await fetch(apiUrl(path`/u/${slug}/unlock`), {
			method: "POST",
			headers: {
				...(await callerHeaders()),
				"Content-Type": "application/json",
			},
			body: JSON.stringify({ passcode }),
			cache: "no-store",
		})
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
