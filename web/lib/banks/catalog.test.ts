import { describe, expect, it } from "vitest"

import { BANK_CATALOG, findBank } from "@/lib/banks/catalog"

/**
 * The catalog only ever pre-fills a form, so a wrong entry produces a wrong
 * suggestion rather than a wrong record. These tests guard the invariants that
 * would break the form itself rather than merely mislead.
 */
describe("bank catalog", () => {
	it("gives every entry a unique id", () => {
		const ids = BANK_CATALOG.map((bank) => bank.id)

		expect(new Set(ids).size).toBe(ids.length)
	})

	it("fills the fields the create form marks required", () => {
		for (const bank of BANK_CATALOG) {
			expect(bank.name.trim(), bank.id).not.toBe("")
			expect(bank.senderPattern.trim(), bank.id).not.toBe("")
			expect(bank.country.trim(), bank.id).not.toBe("")
		}
	})

	/**
	 * The API matches this as a substring of the From address. A bare word
	 * would match far too much, so an entry has to be anchored on a domain.
	 */
	it("anchors every sender pattern on a domain", () => {
		for (const bank of BANK_CATALOG) {
			expect(bank.senderPattern, bank.id).toMatch(
				/^@[a-z0-9.-]+$/,
			)
		}
	})

	it("keeps keyword lists free of blank entries", () => {
		for (const bank of BANK_CATALOG) {
			for (const keyword of bank.contentKeywords) {
				expect(keyword.trim(), bank.id).not.toBe("")
			}
		}
	})

	it("finds an entry by id and nothing by an unknown one", () => {
		expect(findBank("fineco")?.name).toBe("FinecoBank")
		expect(findBank("not-a-bank")).toBeUndefined()
	})
})

describe("sender patterns", () => {
	// Sender matching compares whole domain labels, so a truncated pattern
	// ("@paypal.") matches nothing and the bank's mail is silently dropped.
	it.each(
		BANK_CATALOG.map((bank) => [bank.id, bank.senderPattern]),
	)("%s names a whole domain", (_, pattern) => {
		expect(pattern).toMatch(/^@?[a-z0-9-]+(\.[a-z0-9-]+)+$/)
	})
})
