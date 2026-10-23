import { describe, expect, it } from "vitest"

import {
	detectPayoutMethod,
	handleFromInput,
} from "@/lib/payouts/detect"

describe("detectPayoutMethod", () => {
	it("recognises an IBAN however it was typed, and checks it", () => {
		expect(
			detectPayoutMethod("it60 x054 2811 1010 0000 0123 456"),
		).toEqual({
			kind: "iban",
			value: "IT60X0542811101000000123456",
			valid: true,
		})
	})

	it("flags an IBAN with a mistyped digit instead of accepting it", () => {
		expect(
			detectPayoutMethod("IT60X0542811101000000123465")?.valid,
		).toBe(false)
	})

	it.each([
		["https://paypal.me/annarossi", "paypal", "annarossi"],
		["paypal.me/annarossi/10EUR", "paypal", "annarossi"],
		[
			"https://www.paypal.com/paypalme/annarossi",
			"paypal",
			"annarossi",
		],
		["https://revolut.me/annarossi", "revolut", "annarossi"],
		["revolut.me/@annarossi?amount=5", "revolut", "annarossi"],
		[
			"https://www.satispay.com/app/pay/annarossi",
			"satispay",
			"annarossi",
		],
	] as const)("reads %s as %s", (input, kind, value) => {
		expect(detectPayoutMethod(input)).toEqual({
			kind,
			value,
			valid: true,
		})
	})

	it.each([
		"",
		"anna",
		"hello world",
		"https://example.com/anna",
		"paypal.me",
	])("leaves %j undecided", (input) => {
		expect(detectPayoutMethod(input)).toBeNull()
	})

	it("does not mistake a look-alike host for the real one", () => {
		expect(
			detectPayoutMethod("https://paypal.me.evil.tld/anna"),
		).toBeNull()
	})
})

describe("handleFromInput", () => {
	it.each(["anna", "@anna", "https://revolut.me/anna", " anna "])(
		"reduces %j to the handle",
		(input) => {
			expect(handleFromInput(input)).toBe("anna")
		},
	)
})
