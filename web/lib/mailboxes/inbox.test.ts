import { describe, expect, it } from "vitest"

import {
	groupOf,
	isUnrecognised,
	matchesSender,
	verdictOf,
} from "@/lib/mailboxes/inbox"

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

	it("flags a lookalike domain, which only ends the same way", () => {
		expect(
			isUnrecognised(
				notice("noreply@evilintesasanpaolo.com"),
				sources,
			),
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

describe("matchesSender", () => {
	/** The phone's SenderMatch tests, case for case. */
	it.each([
		["@intesasanpaolo.com", "noreply@intesasanpaolo.com", true],
		[
			"@intesasanpaolo.com",
			"noreply@Notifiche.IntesaSanpaolo.com",
			true,
		],
		["intesasanpaolo.com", "noreply@intesasanpaolo.com", true],
		["service@paypal.com", "SERVICE@paypal.com", true],
		["service@paypal.com", "other@paypal.com", false],
		[
			"@intesasanpaolo.com",
			"noreply@intesasanpaolo.com.attacker.tld",
			false,
		],
		[
			"@intesasanpaolo.com",
			"noreply@evilintesasanpaolo.com",
			false,
		],
		["@bank.example", "noreply@notbank.example", false],
		["@bank.example", "no-at-sign", false],
		["", "noreply@bank.example", false],
		["@", "noreply@bank.example", false],
	])("%s vs %s is %s", (pattern, from, expected) => {
		expect(matchesSender(pattern, from)).toBe(expected)
	})
})

describe("groupOf", () => {
	it.each([
		[{ kind: "Notification", outcome: "Matched" }, "payments"],
		[{ kind: "Notification", outcome: "Ambiguous" }, "review"],
		[
			{ kind: "Notification", outcome: "NotATransaction" },
			"ignored",
		],
		[{ kind: "Notification", outcome: null }, "ignored"],
		[{ kind: "Unreadable", outcome: null }, "ignored"],
		[{ kind: "ProviderMessage", outcome: null }, "setup"],
		[{ kind: "VerificationProbe", outcome: null }, "setup"],
	] as const)("puts %j in %s", (entry, group) => {
		expect(groupOf(entry)).toBe(group)
	})
})
