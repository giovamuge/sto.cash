import { NextResponse, type NextRequest } from "next/server"

import { startSession } from "@/lib/session"
import { callerHeaders } from "@/lib/api/caller"
import { apiUrl, path } from "@/lib/api/url"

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
 * JSON body and leaves as an httpOnly cookie. A sign-in the phone app started
 * gets no session at all: the API answers with a one-time handoff code, sent
 * on to the app as a `stocash://auth` link, which only the app's own verifier
 * can redeem.
 */
const APP_CALLBACK = "stocash://auth"

export async function GET(
	request: NextRequest,
	{ params }: { params: Promise<{ provider: string }> },
) {
	const { provider } = await params
	return complete(request, provider, request.nextUrl.searchParams)
}

/**
 * Apple answers with a form POST (`response_mode=form_post`), the only mode
 * it allows when the email is asked for. Same fields, another envelope.
 */
export async function POST(
	request: NextRequest,
	{ params }: { params: Promise<{ provider: string }> },
) {
	const { provider } = await params
	const form = await request.formData().catch(() => new FormData())
	const fields = new URLSearchParams()
	for (const [key, value] of form) {
		if (typeof value === "string") {
			fields.set(key, value)
		}
	}
	return complete(request, provider, fields)
}

async function complete(
	request: NextRequest,
	provider: string,
	incoming: URLSearchParams,
) {
	const query = new URLSearchParams()
	for (const key of ["code", "state", "error"]) {
		const value = incoming.get(key)
		if (value) {
			query.set(key, value)
		}
	}

	const response = await fetch(
		apiUrl(`${path`/auth/${provider}/callback`}?${query}`),
		{ headers: await callerHeaders(), cache: "no-store" },
	)

	const failed = NextResponse.redirect(
		new URL("/signin?error=oauth", request.nextUrl.origin),
		// 303: after Apple's POST the browser must GET the next page.
		303,
	)

	if (!response.ok) {
		return failed
	}

	const result = (await response.json()) as {
		token?: string
		handoff?: string
	}

	if (result.handoff) {
		const app = new URL(APP_CALLBACK)
		app.searchParams.set("code", result.handoff)
		return NextResponse.redirect(app, 303)
	}

	if (!result.token) {
		return failed
	}

	await startSession(result.token)

	return NextResponse.redirect(
		new URL("/", request.nextUrl.origin),
		303,
	)
}
