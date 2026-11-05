import { describe, expect, it } from "vitest"

import {
	filterFormatOf,
	forwardingKindOf,
	guessForwardingKind,
} from "@/lib/mailboxes/forwarding-kind"

describe("guessForwardingKind", () => {
	it("reads Gmail and Outlook from their own domains", () => {
		expect(guessForwardingKind("Mario@Gmail.com")).toBe("Gmail")
		expect(guessForwardingKind("mario@hotmail.it")).toBe(
			"Outlook",
		)
	})

	it("calls a company domain Other, for the owner to correct", () => {
		expect(guessForwardingKind("mario@studio-rossi.it")).toBe(
			"Other",
		)
	})
})

describe("forwardingKindOf", () => {
	it("recovers Outlook from a Manual mailbox's address", () => {
		expect(
			forwardingKindOf({
				address: "mario@outlook.com",
				provider: "Manual",
			}),
		).toBe("Outlook")
		expect(filterFormatOf("Outlook")).toBe("Manual")
	})

	it("keeps a Workspace address set up as Gmail as Gmail", () => {
		expect(
			forwardingKindOf({
				address: "mario@studio-rossi.it",
				provider: "Gmail",
			}),
		).toBe("Gmail")
	})
})
