import { describe, expect, it } from "vitest"

import { connectUrl } from "@/lib/mailboxes/connect-url"

describe("connectUrl", () => {
	it("is the bare entry point with nothing to carry", () => {
		expect(connectUrl()).toBe("/inbox/connect")
	})

	it("carries ids and flags, and nothing that is absent", () => {
		expect(
			connectUrl({
				mailbox: "m1",
				account: "a1",
				confirmed: true,
				probe: undefined,
			}),
		).toBe("/inbox/connect?mailbox=m1&confirmed=1&account=a1")
	})

	it("encodes what it carries", () => {
		expect(connectUrl({ mailbox: "a&b" })).toBe(
			"/inbox/connect?mailbox=a%26b",
		)
	})
})
