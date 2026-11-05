import { describe, expect, it } from "vitest"

import { finalSlug, isSlug, toSlug } from "@/lib/link/slug"

describe("isSlug", () => {
	it("accepts what finalSlug produces once long enough", () => {
		expect(isSlug("mario")).toBe(true)
		expect(isSlug("mario-rossi-2")).toBe(true)
	})

	it("rejects the wrong length, case, edges and characters", () => {
		for (const bad of [
			"ab",
			"a".repeat(33),
			"Mario",
			"-mario",
			"mario-",
			"ma--rio",
			"../x",
			"ma rio",
		]) {
			expect(isSlug(bad), bad).toBe(false)
		}
	})
})

describe("finalSlug", () => {
	/** The phone's LinkSlug tests, case for case. */
	it.each([
		["Mario Rossì", "mario-rossi"],
		["  Anna  & Co. ", "anna-co"],
		["ÀÉÎ", "aei"],
	])("folds %o to %o", (input, expected) => {
		expect(finalSlug(input)).toBe(expected)
	})

	it("strips every non-spacing mark, not only Latin accents", () => {
		// A Devanagari virama is a non-spacing mark outside U+0300–U+036F.
		expect(finalSlug("a\u094Db")).toBe("ab")
	})

	it("stops at 32 characters without leaving a separator", () => {
		const long = `${"a".repeat(31)} b`
		expect(finalSlug(long)).toBe("a".repeat(31))
		expect(finalSlug("x".repeat(40))).toHaveLength(32)
	})
})

describe("toSlug", () => {
	it("keeps a trailing separator while the owner is still typing", () => {
		expect(toSlug("mario ")).toBe("mario-")
		expect(toSlug("-mario")).toBe("mario")
	})
})
