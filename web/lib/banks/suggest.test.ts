import { describe, expect, it } from "vitest"

import type { PayoutAccount } from "@/lib/api/payouts"
import { suggestCatalogBank } from "@/lib/banks/suggest"

function account(fields: Partial<PayoutAccount>): PayoutAccount {
	return {
		id: "1",
		displayName: "x",
		iban: null,
		holderName: null,
		bic: null,
		payPalHandle: null,
		satispayHandle: null,
		revolutHandle: null,
		isDefault: true,
		supportsSepaQr: false,
		notificationSourceId: null,
		createdAt: "2026-01-01T00:00:00Z",
		...fields,
	}
}

describe("suggestCatalogBank", () => {
	it("reads the bank from the IBAN", () => {
		// ABI 03069 — Intesa Sanpaolo.
		expect(
			suggestCatalogBank(
				account({ iban: "IT60X0306911101000000123456" }),
			),
		).toBe("intesa-sanpaolo")
	})

	it("maps a handle account to its own service", () => {
		expect(
			suggestCatalogBank(account({ revolutHandle: "anna" })),
		).toBe("revolut")
	})

	it("suggests nothing it cannot back up", () => {
		expect(
			suggestCatalogBank(
				account({ iban: "IT60X0542811101000000123456" }),
			),
		).toBeUndefined()
		expect(suggestCatalogBank(undefined)).toBeUndefined()
	})
})
