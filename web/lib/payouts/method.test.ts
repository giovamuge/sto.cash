import { describe, expect, it } from "vitest"

import type { PayoutAccount } from "@/lib/api/payouts"
import {
	displayKindOf,
	methodsOf,
	primaryMethodOf,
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

describe("displayKindOf", () => {
	/** The phone's PayoutKinds.Of tests, case for case. */
	it("shows a mixed record as the bank transfer it mostly is", () => {
		expect(
			displayKindOf(
				account({
					iban: "IT60X0542811101000000123456",
					payPalHandle: "anna",
				}),
			),
		).toBe("iban")
	})

	it("shows a handle as its own service", () => {
		expect(
			displayKindOf(account({ revolutHandle: "anna" })),
		).toBe("revolut")
		expect(
			displayKindOf(account({ satispayHandle: "anna" })),
		).toBe("satispay")
	})

	it("shows an account with no method as a bank transfer", () => {
		expect(displayKindOf(account({}))).toBe("iban")
	})
})
