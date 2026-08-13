import { NextResponse, type NextRequest } from "next/server"

import { SESSION_COOKIE } from "@/lib/session"

/**
 * Keeps signed-out visitors off the app and signed-in ones off the sign-in
 * page. It checks only for the *presence* of the cookie, never its validity:
 * that is the API's job, and asking it here would put a network call in front
 * of every request including static assets.
 *
 * A cookie holding an expired token therefore reaches a page, which then gets
 * a 401 from the API and redirects. That is the correct division — the
 * middleware is routing, not authorization.
 */
/** Reachable by someone who is signing in and has no session yet. */
const AUTH_ROUTES = ["/signin", "/signup", "/verify-email"]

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
const ANONYMOUS_ROUTES = ["/pay", "/api/pay", "/api/auth", "/auth"]

export function middleware(request: NextRequest) {
	const { pathname } = request.nextUrl

	if (
		ANONYMOUS_ROUTES.some((route) => pathname.startsWith(route))
	) {
		return NextResponse.next()
	}

	const signedIn = request.cookies.has(SESSION_COOKIE)
	const isAuthRoute = AUTH_ROUTES.some((route) =>
		pathname.startsWith(route),
	)

	if (!signedIn && !isAuthRoute) {
		const url = request.nextUrl.clone()
		url.pathname = "/signin"
		// Remember where they were headed so sign-in can send them back.
		url.searchParams.set("next", pathname)
		return NextResponse.redirect(url)
	}

	// Verifying an email is something a signed-in user does too, so it is the
	// one auth route they are not bounced away from.
	if (
		signedIn &&
		isAuthRoute &&
		!pathname.startsWith("/verify-email")
	) {
		const url = request.nextUrl.clone()
		url.pathname = "/"
		url.search = ""
		return NextResponse.redirect(url)
	}

	return NextResponse.next()
}

export const config = {
	// Everything except Next's own assets and the favicon. Running the
	// middleware on static files would cost a function invocation per image.
	matcher: ["/((?!_next/static|_next/image|favicon.ico).*)"],
}
