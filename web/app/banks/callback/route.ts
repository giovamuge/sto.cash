import { NextResponse, type NextRequest } from "next/server"

import { callerHeaders } from "@/lib/api/caller"
import { apiUrl } from "@/lib/api/url"

/**
 * Where the bank sends the owner back after the consent (Enable Banking's
 * redirect URL: `${OAuth__RedirectBaseUrl}/banks/callback`).
 *
 * Anonymous on purpose, like Gmail's: the single-use state the bank echoes
 * back says whose account this is, and the API checks it. The code and state
 * go straight to the API server-side; the owner lands on the account page
 * the flow started from, told how it went.
 */
/**
 * The return path the phone app asks for: the consent runs in a system
 * authentication session waiting for a `stocash://` link, so the outcome is
 * handed straight back to the app rather than to a console page.
 */
const APP_RETURN = "/banks/app"
const APP_CALLBACK = "stocash://bank"

const OUTCOMES = new Set([
	"connected",
	"declined",
	"rejected",
	"invalid_state",
	"not_configured",
])

export async function GET(request: NextRequest) {
	const incoming = request.nextUrl.searchParams
	const query = new URLSearchParams()
	for (const key of ["code", "state", "error"]) {
		const value = incoming.get(key)
		if (value) {
			query.set(key, value)
		}
	}

	const response = await fetch(
		apiUrl(`/bank-connections/callback?${query}`),
		{ headers: await callerHeaders(), cache: "no-store" },
	)
	const result = (await response.json().catch(() => ({}))) as {
		status?: string
		returnUrl?: string | null
	}

	// The API refused anything but a site-relative path when the flow
	// started; this only picks the landing page.
	const landing =
		result.returnUrl === APP_RETURN
			? new URL(APP_CALLBACK)
			: new URL(
					result.returnUrl ?? "/payout-methods",
					request.nextUrl.origin,
				)
	landing.searchParams.set(
		"bank",
		OUTCOMES.has(result.status ?? "")
			? result.status!
			: "rejected",
	)
	return NextResponse.redirect(landing)
}
