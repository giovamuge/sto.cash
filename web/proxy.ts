import { NextResponse, type NextRequest } from "next/server"

import { isProfilePath } from "@/lib/app-routes"
import { SESSION_COOKIE, SESSION_EXPIRED } from "@/lib/session"

/** Reachable by someone who is signing in and has no session yet. */
const AUTH_ROUTES = [
	"/signin",
	"/signup",
	"/verify-email",
	"/forgot-password",
	"/reset-password",
]

/**
 * Reachable by someone who will never have a session at all.
 *
 * The payer is the obvious case, but the OAuth entry and exit belong here too:
 * a visitor clicking "Continue with Google" is by definition signed out, and
 * the provider redirects them back to the callback still signed out — that
 * route is what *creates* the session. Bouncing either to /signin would make
 * external sign-in impossible, and bouncing the event route would silently
 * drop every payer's activity.
 */
const ANONYMOUS_ROUTES = [
	"/pay",
	"/api/pay",
	"/api/auth",
	"/auth",
	// Google's return from a Gmail grant: the state authenticates it, and a
	// grant started from the phone app arrives with no console session.
	"/mailboxes",
	// The bank's return from a consent: the same, for the bank feed.
	"/banks/callback",
]

/**
 * Whether a path is, or is inside, one of `routes`.
 *
 * Compared segment by segment rather than with `startsWith`, which is how this
 * went wrong: "/payments".startsWith("/pay") is true, so the two most
 * sensitive routes in the app — the ledger and the payout accounts — were
 * being treated as public and served to anyone with no session at all. A
 * prefix is not a path, and "/pay" must match "/pay" and "/pay/TOKEN" without
 * also matching "/payments".
 */
function matches(pathname: string, routes: string[]): boolean {
	return routes.some(
		(route) =>
			pathname === route || pathname.startsWith(`${route}/`),
	)
}

/**
 * Keeps signed-out visitors off the app and signed-in ones off the sign-in
 * page. It checks only for the *presence* of the cookie, never its validity:
 * that is the API's job, and asking it here would put a network call in front
 * of every request including static assets.
 *
 * A cookie holding an expired token therefore reaches a page, which then gets
 * a 401 from the API and redirects. That is the correct division — this is
 * routing, not authorization.
 *
 * Named `proxy` and living in proxy.ts: Next.js 16 renamed the convention, and
 * the old name logs a deprecation on every boot.
 */
export function proxy(request: NextRequest) {
	const { pathname } = request.nextUrl

	// Someone's public link — sto.cash/mario — is for visitors with no
	// session, exactly like a payment link.
	if (
		matches(pathname, ANONYMOUS_ROUTES) ||
		isProfilePath(pathname)
	) {
		return NextResponse.next()
	}

	const signedIn = request.cookies.has(SESSION_COOKIE)
	const isAuthRoute = matches(pathname, AUTH_ROUTES)

	if (!signedIn && !isAuthRoute) {
		const url = request.nextUrl.clone()
		url.pathname = "/signin"
		// Remember where they were headed so sign-in can send them back.
		url.searchParams.set("next", pathname)
		return NextResponse.redirect(url)
	}

	// Verifying an email is something a signed-in user does too, so it is the
	// one auth route they are not bounced away from — and neither is a
	// sign-in the app itself asked for after the API rejected the session.
	const repudiated =
		request.nextUrl.searchParams.has(SESSION_EXPIRED)

	// The layout that got the 401 could not delete the cookie; this response
	// can. Left in place, it would still read as "signed in" on the next
	// click — "Create an account" bounced to the app, the app back here — so
	// the visitor could never leave the sign-in page.
	if (signedIn && repudiated) {
		const response = NextResponse.next()
		response.cookies.delete(SESSION_COOKIE)
		return response
	}

	if (
		signedIn &&
		isAuthRoute &&
		!repudiated &&
		// A reset link is opened from an email, on whatever device it lands:
		// one still holding a session must reach it too.
		!matches(pathname, ["/verify-email", "/reset-password"])
	) {
		const url = request.nextUrl.clone()
		url.pathname = "/"
		url.search = ""
		return NextResponse.redirect(url)
	}

	return NextResponse.next()
}

export const config = {
	// Everything except Next's own assets and the brand images (the coin, as
	// favicon, home-screen icon and in the wordmark). Running this on static
	// files would cost a function invocation per image — and would send a
	// payer with no session to sign in for the coin on their payment page.
	matcher: [
		"/((?!_next/static|_next/image|favicon.ico|icon.png|apple-icon.png|brand/).*)",
	],
}
