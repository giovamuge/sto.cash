import { describe, expect, it } from "vitest"

import { isUnrecognised, verdictOf } from "@/lib/mailboxes/inbox"

describe("verdictOf", () => {
	it.each([
		["Matched", "settled"],
		["AlreadyPaid", "settled"],
		["ReviewRequired", "review"],
		["Ambiguous", "review"],
		["NotATransaction", "notATransaction"],
		["SomethingNew", "unmatched"],
	])("reads %s as %s", (outcome, verdict) => {
		expect(verdictOf({ kind: "Notification", outcome })).toBe(
			verdict,
		)
	})

	it("reads a notification without an outcome as unmatched", () => {
		expect(
			verdictOf({ kind: "Notification", outcome: null }),
		).toBe("unmatched")
	})

	it("has no verdict for what is not a bank notice", () => {
		expect(
			verdictOf({ kind: "ProviderMessage", outcome: null }),
		).toBeNull()
		expect(
			verdictOf({ kind: "VerificationProbe", outcome: null }),
		).toBeNull()
	})
})

describe("isUnrecognised", () => {
	const sources = [{ senderPattern: "@intesasanpaolo.com" }]
	const notice = (
		from: string,
		notificationSourceId: string | null = null,
	) => ({
		kind: "Notification" as const,
		from,
		notificationSourceId,
	})

	it("flags a notice from a sender none of the banks writes from", () => {
		expect(
			isUnrecognised(notice("noreply@other.example"), sources),
		).toBe(true)
	})

	it("does not flag a sender that matches a bank by domain", () => {
		expect(
			isUnrecognised(
				notice("noreply@intesasanpaolo.com"),
				sources,
			),
		).toBe(false)
	})

	it("does not flag a notice attributed to a source", () => {
		expect(
			isUnrecognised(
				notice("noreply@other.example", "s1"),
				sources,
			),
		).toBe(false)
	})

	it("only judges bank notices", () => {
		expect(
			isUnrecognised(
				{
					kind: "ProviderMessage",
					from: "x@y.example",
					notificationSourceId: null,
				},
				sources,
			),
		).toBe(false)
	})
})
