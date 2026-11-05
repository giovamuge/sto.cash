import { describe, expect, it } from "vitest"

import { bankFromIban } from "@/lib/banks/from-iban"

/** Intesa Sanpaolo — ABI 03069 sits at positions 5–10. */
const INTESA = "IT60X0306911101000000123456"

describe("bankFromIban", () => {
	it("names the bank the IBAN belongs to", () => {
		expect(bankFromIban(INTESA)?.name).toBe("Intesa Sanpaolo")
	})

	/**
	 * The whole point of deriving the bank: it also yields the sender domain
	 * the reconciliation filter needs, so the user never picks it from a
	 * second list.
	 */
	it("carries the sender domain used to prefill the filter", () => {
		expect(bankFromIban(INTESA)?.senderPattern).toBe(
			"@intesasanpaolo.com",
		)
	})

	/** An unrecognised code must degrade quietly, never throw. */
	it("returns null for an ABI it does not know", () => {
		expect(bankFromIban("IT60X9999911101000000123456")).toBeNull()
	})

	it("returns null for incomplete input", () => {
		expect(bankFromIban("IT60X03")).toBeNull()
		expect(bankFromIban("")).toBeNull()
	})
})

describe("bankFromIban register fallback", () => {
	it("names a bank the curated list does not carry", () => {
		// ABI 03097 — Aareal Bank, present only in the register.
		expect(
			bankFromIban("IT60X0309711101000000123456")?.name,
		).toBe("Aareal Bank AG")
	})
})
