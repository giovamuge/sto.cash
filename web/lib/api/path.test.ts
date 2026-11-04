import { describe, expect, it } from "vitest"

import { path } from "@/lib/api/client"

describe("path", () => {
	it("keeps an id one path segment whatever it contains", () => {
		expect(path`/payout-accounts/${"../auth/me"}`).toBe(
			"/payout-accounts/..%2Fauth%2Fme",
		)
	})

	it("leaves an ordinary id as it is", () => {
		expect(path`/payments/${"852c19a2-bc7a-4f8e"}/activity`).toBe(
			"/payments/852c19a2-bc7a-4f8e/activity",
		)
	})
})
