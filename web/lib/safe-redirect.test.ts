import { describe, expect, it } from "vitest"

import { safeRedirectPath } from "@/lib/safe-redirect"

describe("safeRedirectPath", () => {
	it("keeps a site-relative path", () => {
		expect(safeRedirectPath("/payments")).toBe("/payments")
		expect(safeRedirectPath("/payments?status=Paid")).toBe(
			"/payments?status=Paid",
		)
	})

	// The whole reason this function exists: a link that starts on sto.cash
	// and ends somewhere else is how a phishing page borrows our credibility.
	it.each([
		"https://evil.example",
		"http://evil.example",
		// Protocol-relative — the browser reads this as absolute.
		"//evil.example",
		// Some browsers normalise the backslash to a forward slash.
		"/\\evil.example",
		"javascript:alert(1)",
		"evil.example",
	])("refuses %s", (hostile) => {
		expect(safeRedirectPath(hostile)).toBe("/")
	})

	it("falls back for anything that is not a usable string", () => {
		expect(safeRedirectPath(null)).toBe("/")
		expect(safeRedirectPath(undefined)).toBe("/")
		expect(safeRedirectPath("")).toBe("/")
		expect(safeRedirectPath(42)).toBe("/")
	})

	it("honours a caller-supplied fallback", () => {
		expect(safeRedirectPath("//evil.example", "/signin")).toBe(
			"/signin",
		)
	})
})
