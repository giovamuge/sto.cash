import "server-only"

import { cookies } from "next/headers"

/**
 * The session token as the browser sees it: not at all.
 *
 * StoCash issues an opaque bearer token (`st_…`). It is put straight into an
 * httpOnly cookie, so no script can read it and every API call is made by the
 * server. `sameSite: "lax"` keeps it off cross-site requests while still
 * surviving the top-level navigation back from an OAuth provider.
 *
 * The lifetime deliberately mirrors the API's absolute session ceiling rather
 * than its idle window. The cookie outliving the token is harmless — the API
 * rejects it and the user signs in again — whereas the cookie expiring while
 * the token is still valid would log people out for no reason.
 */
export const SESSION_COOKIE = "stocash_session"

/**
 * Marks a redirect to sign-in as "the API rejected the session you are
 * holding", which is different from "you have no session".
 *
 * A page cannot delete a cookie — only a Server Action or a Route Handler can
 * — so a layout that gets a 401 can redirect but cannot clear what caused it.
 * Without this marker the proxy sees the cookie, assumes the visitor is signed
 * in, bounces them off /signin, the layout gets 401 again, and the browser
 * gives up with ERR_TOO_MANY_REDIRECTS. The login page becomes unreachable
 * precisely when it is the only page that would help.
 *
 * The proxy deletes the stale cookie when it sees this marker, so the visitor
 * is signed out from then on — and can reach sign-up, not only sign-in.
 */
export const SESSION_EXPIRED = "expired"

const ABSOLUTE_LIFETIME_SECONDS = 30 * 24 * 60 * 60

export async function startSession(token: string) {
	const store = await cookies()

	store.set(SESSION_COOKIE, token, {
		httpOnly: true,
		sameSite: "lax",
		secure: process.env.NODE_ENV === "production",
		path: "/",
		maxAge: ABSOLUTE_LIFETIME_SECONDS,
	})
}

export async function endSession() {
	const store = await cookies()
	store.delete(SESSION_COOKIE)
}

export async function hasSession(): Promise<boolean> {
	const store = await cookies()
	return store.has(SESSION_COOKIE)
}
