import { describe, expect, it } from "vitest"

import {
	formatIban,
	institutionCode,
	isValidIban,
	looksLikeIban,
	normalizeIban,
} from "@/lib/banks/iban"

/** Intesa Sanpaolo — ABI 03069 sits at positions 5–10. */
const INTESA = "IT60X0306911101000000123456"

describe("normalizeIban", () => {
	it("strips the spacing people paste or type", () => {
		expect(normalizeIban("it60 x030 6911 1010")).toBe(
			"IT60X03069111010",
		)
		expect(normalizeIban("IT60-X030-6911")).toBe("IT60X0306911")
	})
})

describe("looksLikeIban", () => {
	it("accepts a well-formed IBAN however it was typed", () => {
		expect(looksLikeIban(INTESA)).toBe(true)
		expect(looksLikeIban(formatIban(INTESA))).toBe(true)
		expect(looksLikeIban(INTESA.toLowerCase())).toBe(true)
	})

	it.each([
		"",
		"IT",
		"IT60",
		"1T60X0306911101000000123456",
		"hello",
	])("rejects %o", (input) => {
		expect(looksLikeIban(input)).toBe(false)
	})
})

describe("institutionCode", () => {
	it("reads the Italian ABI from positions 5 to 10", () => {
		expect(institutionCode(INTESA)).toBe("03069")
	})

	it("reads it from a formatted IBAN too", () => {
		expect(institutionCode(formatIban(INTESA))).toBe("03069")
	})

	/**
	 * Only the Italian layout is decoded so far. Returning null for the rest is
	 * the designed outcome, not a gap to guard against: the caller falls back
	 * to a plain editable name field.
	 */
	it("returns null for a country whose layout it cannot read", () => {
		expect(institutionCode("DE89370400440532013000")).toBeNull()
	})

	it("returns null for input that is not an IBAN", () => {
		expect(institutionCode("not an iban")).toBeNull()
	})
})

describe("formatIban", () => {
	it("groups in fours so it can be read back against a statement", () => {
		expect(formatIban(INTESA)).toBe(
			"IT60 X030 6911 1010 0000 0123 456",
		)
	})

	it("leaves no trailing separator on an exact multiple of four", () => {
		expect(formatIban("IT60X030")).toBe("IT60 X030")
	})
})

describe("isValidIban", () => {
	it("accepts IBANs whose check digits are right", () => {
		expect(isValidIban("IT60 X054 2811 1010 0000 0123 456")).toBe(
			true,
		)
		expect(isValidIban("DE89370400440532013000")).toBe(true)
	})

	it("rejects one transposed digit", () => {
		expect(isValidIban("IT60X0542811101000000123465")).toBe(false)
	})
})
