import { describe, expect, it } from "vitest"

import {
	handleLink,
	payPalLink,
	revolutLink,
	satispayLink,
} from "@/lib/pay/links"

describe("payment links", () => {
	it("builds a paypal.me link carrying the amount", () => {
		expect(payPalLink("annarossi", 42.5, "usd")).toBe(
			"https://paypal.me/annarossi/42.50USD",
		)
		expect(payPalLink("annarossi", 42.5)).toBe(
			"https://paypal.me/annarossi/42.50EUR",
		)
	})

	it("builds a plain profile link when there is no amount", () => {
		expect(payPalLink("annarossi")).toBe(
			"https://paypal.me/annarossi",
		)
		expect(revolutLink("annarossi")).toBe(
			"https://revolut.me/annarossi",
		)
	})

	it("never puts an amount into a Satispay or Revolut link", () => {
		expect(handleLink("revolut", "anna", 10)).toBe(
			"https://revolut.me/anna",
		)
		expect(handleLink("satispay", "anna", 10)).not.toContain("10")
	})

	it("escapes a handle rather than trusting it into the URL", () => {
		expect(payPalLink("a/../b", 1)).toContain("a%2F..%2Fb")
		expect(satispayLink("a b")).toContain("a%20b")
		expect(revolutLink("a?b")).toContain("a%3Fb")
	})
})
