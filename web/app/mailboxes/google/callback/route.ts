import { NextResponse, type NextRequest } from "next/server"

import { callerHeaders } from "@/lib/api/caller"
import { apiUrl } from "@/lib/api/url"

/**
 * Where Google sends the owner back after granting (or refusing) read-only
 * access to their Gmail. Registered at Google as
 * `${OAuth__RedirectBaseUrl}/mailboxes/google/callback`.
 *
 * Anonymous on purpose: the owner may have started from the phone app, whose
 * browser holds no console session. The single-use state Google echoes back
 * is what says whose mailbox this is, and the API checks it. The code and
 * state go straight to the API server-side, like sign-in's callback.
 */
/**
 * The return path the phone app asks for. The app opens Google inside a
 * system authentication session that is waiting for a `stocash://` link, so
 * instead of landing on a console page — the browser has no session — the
 * outcome is handed straight back to the app, which closes the sheet.
 */
const APP_RETURN = "/mailboxes/app"
const APP_CALLBACK = "stocash://gmail"

const OUTCOMES = new Set([
	"declined",
	"scope_not_granted",
	"rejected",
	"invalid_state",
	"not_configured",
	"plan_limit",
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
		apiUrl(`/connected-mailboxes/gmail/callback?${query}`),
		{ headers: await callerHeaders(), cache: "no-store" },
	)
	const result = (await response.json().catch(() => ({}))) as {
		status?: string
		returnUrl?: string | null
		mailboxId?: string | null
	}

	// The API already refused anything but a site-relative path when the
	// flow started; this only picks the landing page.
	const landing =
		result.returnUrl === APP_RETURN
			? new URL(APP_CALLBACK)
			: new URL(
					result.returnUrl ?? "/inbox/connect",
					request.nextUrl.origin,
				)

	if (response.ok && result.mailboxId) {
		landing.searchParams.set("mailbox", result.mailboxId)
	} else {
		landing.searchParams.set(
			"gmail",
			OUTCOMES.has(result.status ?? "")
				? result.status!
				: "rejected",
		)
	}

	return NextResponse.redirect(landing)
}
