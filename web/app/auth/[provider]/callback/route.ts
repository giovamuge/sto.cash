import { NextResponse, type NextRequest } from "next/server"

import { startSession } from "@/lib/session"
import { callerHeaders } from "@/lib/api/caller"

/**
 * Where the provider sends the user back.
 *
 * This service is the registered redirect URI — configure the API with
 * `OAuth__RedirectBaseUrl` pointing here — because the browser has to land
 * somewhere that can set a cookie, and the API's callback answers with JSON.
 *
 * The code and state are handed straight to the API server-side. The API
 * rebuilds the same redirect URI from its own configuration when it exchanges
 * the code, so both sides must be given the same public origin; a mismatch is
 * rejected by the provider, which is the intended failure.
 *
 * The session token therefore never touches the browser: it arrives here in a
 * JSON body and leaves as an httpOnly cookie.
 */
const API_URL = process.env.STOCASH_API_URL ?? "http://localhost:5145"

export async function GET(
	request: NextRequest,
	{ params }: { params: Promise<{ provider: string }> },
) {
	const { provider } = await params
	const incoming = request.nextUrl.searchParams

	const query = new URLSearchParams()
	for (const key of ["code", "state", "error"]) {
		const value = incoming.get(key)
		if (value) {
			query.set(key, value)
		}
	}

	const response = await fetch(
		`${API_URL}/auth/${encodeURIComponent(provider)}/callback?${query}`,
		{ headers: await callerHeaders(), cache: "no-store" },
	)

	if (!response.ok) {
		return NextResponse.redirect(
			new URL("/signin?error=oauth", request.nextUrl.origin),
		)
	}

	const result = (await response.json()) as { token?: string }

	if (!result.token) {
		return NextResponse.redirect(
			new URL("/signin?error=oauth", request.nextUrl.origin),
		)
	}

	await startSession(result.token)

	return NextResponse.redirect(new URL("/", request.nextUrl.origin))
}
