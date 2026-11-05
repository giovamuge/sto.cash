import { describe, expect, it } from "vitest"

import { bankStatus } from "@/lib/mailboxes/bank-status"

describe("bankStatus", () => {
	it("waits for the bank's own mail after the probe connected it", () => {
		expect(
			bankStatus(
				{ state: "Connected", firstNotificationAt: null },
				{ state: "Connected" },
			),
		).toBe("waiting")
	})

	it("receives once a notification from the bank came through", () => {
		expect(
			bankStatus(
				{
					state: "Connected",
					firstNotificationAt: "2026-10-29",
				},
				{ state: "Connected" },
			),
		).toBe("receiving")
	})

	it("is still being set up while its email is unproven", () => {
		expect(
			bankStatus(
				{ state: "Pending", firstNotificationAt: null },
				{ state: "Pending" },
			),
		).toBe("setup")
	})

	it("follows its email when the email is disconnected", () => {
		expect(
			bankStatus(
				{
					state: "Connected",
					firstNotificationAt: "2026-10-29",
				},
				{ state: "Disconnected" },
			),
		).toBe("disconnected")
	})
})
