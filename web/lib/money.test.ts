import { describe, expect, it } from "vitest"

import { parseAmount } from "@/lib/money"

describe("parseAmount", () => {
	it("reads the plain decimal point", () => {
		expect(parseAmount("42.50")).toBe(42.5)
	})

	/**
	 * The bug this exists for: an Italian keyboard produces a comma, and both
	 * `<input type="number">` and `Number()` treat that amount as invalid.
	 */
	it("reads the comma an Italian keyboard produces", () => {
		expect(parseAmount("42,50")).toBe(42.5)
		expect(parseAmount("0,99")).toBe(0.99)
	})

	it("reads an integer written with neither separator", () => {
		expect(parseAmount("42")).toBe(42)
	})

	it("ignores whitespace around and inside the amount", () => {
		expect(parseAmount("  42,50  ")).toBe(42.5)
		expect(parseAmount("1 234,56")).toBe(1234.56)
	})

	/**
	 * The genuinely ambiguous input. `1.234,56` and `1,234.56` are the same
	 * number in two conventions, and only separator *order* distinguishes
	 * them — guessing from the app locale would misread half the users.
	 */
	it("treats the last separator as the decimal one", () => {
		expect(parseAmount("1.234,56")).toBe(1234.56)
		expect(parseAmount("1,234.56")).toBe(1234.56)
	})

	it("handles several thousands groups", () => {
		expect(parseAmount("1.234.567,89")).toBe(1234567.89)
		expect(parseAmount("1,234,567.89")).toBe(1234567.89)
	})

	/**
	 * Shared with the app's RulesTests: more than two decimals, or a
	 * separator with nothing on one side, is no amount rather than a guess.
	 */
	it.each([
		"1,999",
		"1.234",
		"1.234,567",
		",50",
		"5.",
		"1.234.567",
	])("refuses to guess %o", (input) => {
		expect(parseAmount(input)).toBeNull()
	})

	it.each(["", "   ", "abc", "12abc", "4,,5", "-5", "1.2.3,4,5"])(
		"rejects %o",
		(input) => {
			expect(parseAmount(input)).toBeNull()
		},
	)

	/** A payment for nothing is not a payment. */
	it("rejects zero", () => {
		expect(parseAmount("0")).toBeNull()
		expect(parseAmount("0,00")).toBeNull()
	})
})
