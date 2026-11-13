import { NextRequest } from "next/server"
import { describe, expect, it } from "vitest"

import { SESSION_COOKIE, SESSION_EXPIRED } from "@/lib/session"
import { config, proxy } from "@/proxy"

/**
 * Which routes the proxy lets through, and to whom.
 *
 * Written because it got this wrong in a way nothing would have caught: the
 * public routes were matched with `startsWith`, and "/payments" starts with
 * "/pay". The ledger and the payout accounts — the two most sensitive pages in
 * the console — were served to visitors with no session at all, and they
 * returned 200 rather than redirecting, so nothing looked broken.
 *
 * A prefix is not a path. These cases pin that distinction rather than the
 * implementation, so they stay meaningful if the matching is rewritten again.
 */
function request(pathname: string, signedIn = false): NextRequest {
	const incoming = new NextRequest(
		new URL(pathname, "https://sto.cash"),
	)

	if (signedIn) {
		incoming.cookies.set(SESSION_COOKIE, "a-token")
	}

	return incoming
}

function destination(
	pathname: string,
	signedIn = false,
): string | null {
	const response = proxy(request(pathname, signedIn))
	const location = response.headers.get("location")
	return location === null ? null : new URL(location).pathname
}

describe("signed out", () => {
	it.each([
		"/",
		"/payments",
		"/payments/8f2a",
		"/payout-methods",
		"/banks",
		"/banks/8f2a",
		"/settings",
		"/review",
	])("sends %s to sign-in", (pathname) => {
		expect(destination(pathname)).toBe("/signin")
	})

	// The bug in full: a prefix of a public route is not a public route.
	it("does not mistake /payments for the public /pay route", () => {
		expect(destination("/payments")).toBe("/signin")
	})

	// A single segment like "/authors" is now somebody's public link, so the
	// prefix case is pinned one level down, where no profile can live.
	it("does not mistake /authors/x for the public /auth route", () => {
		expect(destination("/authors/x")).toBe("/signin")
	})

	it("lets a visitor reach somebody's public link", () => {
		expect(destination("/mario-rossi")).toBeNull()
	})

	it.each([
		"/pay",
		"/pay/PAYX7K29Q4M",
		"/api/pay/PAYX7K29Q4M",
		"/auth/callback",
		// Google's return from a Gmail grant, possibly opened from the phone
		// app with no console session; the single-use state authenticates it.
		"/mailboxes/google/callback",
	])("lets a visitor reach %s", (pathname) => {
		expect(destination(pathname)).toBeNull()
	})

	it.each([
		"/signin",
		"/signup",
		"/verify-email",
		"/forgot-password",
		"/reset-password",
	])("lets a visitor reach %s", (pathname) => {
		expect(destination(pathname)).toBeNull()
	})

	it("remembers where the visitor was headed", () => {
		const location = proxy(request("/banks")).headers.get(
			"location",
		)
		expect(new URL(location ?? "").searchParams.get("next")).toBe(
			"/banks",
		)
	})
})

describe("signed in", () => {
	it.each(["/", "/payments", "/banks", "/settings"])(
		"lets a signed-in user reach %s",
		(pathname) => {
			expect(destination(pathname, true)).toBeNull()
		},
	)

	it.each(["/signin", "/signup", "/forgot-password"])(
		"sends %s back to the app",
		(pathname) => {
			expect(destination(pathname, true)).toBe("/")
		},
	)

	// Verifying an address is something a signed-in user does.
	it("still allows verify-email", () => {
		expect(destination("/verify-email", true)).toBeNull()
	})

	// The emailed link may land on a device that still holds a session.
	it("still allows reset-password", () => {
		expect(destination("/reset-password", true)).toBeNull()
	})
})

/**
 * The redirect loop that made the login page unreachable.
 *
 * A layout that gets a 401 can redirect but cannot delete the cookie that
 * caused it — only an action or a route handler can. So the cookie survives
 * the redirect, and without a marker saying why, the proxy reads it as "signed
 * in", bounces the visitor off /signin, the layout gets 401 again, and the
 * browser stops with ERR_TOO_MANY_REDIRECTS.
 */
describe("a session the API has rejected", () => {
	it("reaches sign-in even though the stale cookie is still set", () => {
		expect(
			destination(`/signin?${SESSION_EXPIRED}=1`, true),
		).toBeNull()
	})

	// Otherwise the next click — "Create an account" — still looked signed
	// in, went to the app, got 401 and landed back on sign-in.
	it("deletes the stale cookie", () => {
		const response = proxy(
			request(`/signin?${SESSION_EXPIRED}=1`, true),
		)
		expect(response.headers.get("set-cookie")).toMatch(
			new RegExp(
				`^${SESSION_COOKIE}=;.*Expires=Thu, 01 Jan 1970`,
			),
		)
	})

	it("still bounces an ordinary visit to sign-in", () => {
		expect(destination("/signin", true)).toBe("/")
	})
})

describe("the matcher", () => {
	// The pattern Next applies before the proxy runs at all; anchored as Next
	// anchors it.
	const runs = (pathname: string) =>
		config.matcher.some((pattern) =>
			new RegExp(`^${pattern}$`).test(pathname),
		)

	it("leaves the brand images to anyone, a payer included", () => {
		expect(runs("/icon.png")).toBe(false)
		expect(runs("/apple-icon.png")).toBe(false)
		expect(runs("/brand/coin.png")).toBe(false)
	})

	it("still guards the console, and a profile that happens to be called brand", () => {
		expect(runs("/payments")).toBe(true)
		expect(runs("/brand")).toBe(true)
	})
})
