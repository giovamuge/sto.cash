import { describe, expect, it } from "vitest"

import type { PayoutAccount } from "@/lib/api/payouts"
import {
	methodsOf,
	primaryMethodOf,
	reconcilesAutomatically,
} from "@/lib/payouts/method"

function account(fields: Partial<PayoutAccount>): PayoutAccount {
	return {
		id: "1",
		displayName: "Test",
		iban: null,
		holderName: null,
		bic: null,
		payPalHandle: null,
		satispayHandle: null,
		revolutHandle: null,
		isDefault: false,
		supportsSepaQr: false,
		notificationSourceId: null,
		createdAt: "2026-01-01T00:00:00Z",
		...fields,
	}
}

describe("methodsOf", () => {
	it.each([
		["iban", { iban: "IT60X030" }],
		["paypal", { payPalHandle: "anna" }],
		["revolut", { revolutHandle: "anna" }],
		["satispay", { satispayHandle: "anna" }],
	] as const)("reads back a %s-only record", (kind, fields) => {
		expect(methodsOf(account(fields))).toEqual([kind])
	})

	/**
	 * The API still accepts a record carrying several methods, so the UI has to
	 * show all of them rather than silently hiding the ones it did not expect.
	 */
	it("reports every method a mixed record carries", () => {
		expect(
			methodsOf(
				account({
					iban: "IT60X030",
					payPalHandle: "anna",
					satispayHandle: "anna",
				}),
			),
		).toEqual(["iban", "paypal", "satispay"])
	})

	it("reports none for a record with no method set", () => {
		expect(methodsOf(account({}))).toEqual([])
	})

	it("ignores an empty string as if it were absent", () => {
		expect(methodsOf(account({ iban: "" }))).toEqual([])
	})
})

describe("primaryMethodOf", () => {
	it("prefers the bank transfer on a mixed record", () => {
		expect(
			primaryMethodOf(
				account({ payPalHandle: "anna", iban: "IT60X030" }),
			),
		).toBe("iban")
	})

	it("is null when nothing is configured", () => {
		expect(primaryMethodOf(account({}))).toBeNull()
	})
})

describe("reconcilesAutomatically", () => {
	/** Only the bank notification carries the token back to StoCash. */
	it("is true only for the bank transfer", () => {
		expect(reconcilesAutomatically("iban")).toBe(true)
		expect(reconcilesAutomatically("paypal")).toBe(false)
		expect(reconcilesAutomatically("satispay")).toBe(false)
	})
})
