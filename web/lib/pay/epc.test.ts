import { describe, expect, it } from "vitest"

import {
	buildEpcPayload,
	EPC_MAX_BYTES,
	EpcPayloadError,
	payPalLink,
	satispayLink,
} from "@/lib/pay/epc"

const base = {
	holderName: "Anna Rossi",
	iban: "IT60X0542811101000000123456",
	amount: 42.5,
	reference: "PAYX7K29Q4M",
}

describe("buildEpcPayload", () => {
	it("emits the twelve lines the standard defines, in order", () => {
		const lines = buildEpcPayload(base).split("\n")

		expect(lines).toHaveLength(12)
		expect(lines[0]).toBe("BCD")
		expect(lines[1]).toBe("002")
		expect(lines[2]).toBe("1")
		expect(lines[3]).toBe("SCT")
		expect(lines[5]).toBe("Anna Rossi")
		expect(lines[6]).toBe("IT60X0542811101000000123456")
		expect(lines[7]).toBe("EUR42.50")
	})

	/**
	 * The token has to land in the unstructured field: it is not an ISO 11649
	 * creditor reference, and the two are mutually exclusive.
	 */
	it("puts the token in the unstructured remittance field", () => {
		const lines = buildEpcPayload(base).split("\n")

		expect(lines[9]).toBe("")
		expect(lines[10]).toBe("PAYX7K29Q4M")
	})

	it("always formats the amount with two decimals", () => {
		expect(buildEpcPayload({ ...base, amount: 5 })).toContain(
			"EUR5.00",
		)
		expect(
			buildEpcPayload({ ...base, amount: 1234.5 }),
		).toContain("EUR1234.50")
	})

	it("strips spaces from a pasted IBAN and upper-cases it", () => {
		const payload = buildEpcPayload({
			...base,
			iban: "it60 x054 2811 1010 0000 0123 456",
		})

		expect(payload).toContain("IT60X0542811101000000123456")
	})

	it("leaves the BIC line empty when none is configured", () => {
		expect(buildEpcPayload(base).split("\n")[4]).toBe("")
		expect(
			buildEpcPayload({ ...base, bic: "unccitmm" }).split(
				"\n",
			)[4],
		).toBe("UNCCITMM")
	})

	it("stays within the byte limit for ordinary input", () => {
		const bytes = new TextEncoder().encode(
			buildEpcPayload(base),
		).length

		expect(bytes).toBeLessThanOrEqual(EPC_MAX_BYTES)
	})

	/**
	 * The limit is on encoded bytes, so an accented name costs more than its
	 * character count suggests. A payload over the limit is not rejected by a
	 * banking app — it is scanned into a wrong transfer.
	 */
	it("refuses a payload that exceeds the byte limit", () => {
		expect(() =>
			buildEpcPayload({
				...base,
				reference: "à".repeat(140),
				holderName: "à".repeat(70),
			}),
		).toThrow(EpcPayloadError)
	})

	it("truncates rather than overflowing the capped fields", () => {
		const lines = buildEpcPayload({
			...base,
			holderName: "A".repeat(120),
			reference: "B".repeat(200),
		}).split("\n")

		expect(lines[5]).toHaveLength(70)
		expect(lines[10]).toHaveLength(140)
	})

	it.each([0, -1, 1_000_000_000])(
		"refuses the out-of-range amount %s",
		(amount) => {
			expect(() =>
				buildEpcPayload({ ...base, amount }),
			).toThrow(EpcPayloadError)
		},
	)

	it.each(["holderName", "iban"] as const)(
		"refuses a missing %s",
		(field) => {
			expect(() =>
				buildEpcPayload({ ...base, [field]: "   " }),
			).toThrow(EpcPayloadError)
		},
	)
})

describe("alternative methods", () => {
	it("builds a paypal.me link carrying the amount", () => {
		expect(payPalLink("annarossi", 42.5)).toBe(
			"https://paypal.me/annarossi/42.50EUR",
		)
	})

	it("escapes a handle rather than trusting it into the URL", () => {
		expect(payPalLink("a/../b", 1)).toContain("a%2F..%2Fb")
		expect(satispayLink("a b")).toContain("a%20b")
	})
})
