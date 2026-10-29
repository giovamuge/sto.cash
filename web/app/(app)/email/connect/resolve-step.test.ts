import { describe, expect, it } from "vitest"

import {
	resolveStep,
	stepsFor,
	type ConnectState,
} from "@/app/(app)/email/connect/resolve-step"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"

const gmail = {
	id: "m1",
	provider: "Gmail",
	method: "Forwarding",
	state: "Pending",
} as ConnectedMailbox

const bank = { id: "s1", state: "Pending" } as NotificationSource

function state(overrides: Partial<ConnectState>): ConnectState {
	return {
		selfHosted: false,
		mailbox: null,
		sources: [],
		forwardingConfirmed: false,
		probeSent: false,
		...overrides,
	}
}

describe("resolveStep", () => {
	it("starts by asking which email", () => {
		expect(resolveStep(state({}))).toBe("email")
	})

	it("asks for the banks before any forwarding, so the first filter is complete", () => {
		expect(resolveStep(state({ mailbox: gmail }))).toBe("banks")
	})

	it("stops a Gmail mailbox at Google's confirmation", () => {
		expect(
			resolveStep(state({ mailbox: gmail, sources: [bank] })),
		).toBe("forward")
	})

	it("skips the confirmation for a provider that has none", () => {
		const outlook = {
			...gmail,
			provider: "Manual",
		} as ConnectedMailbox
		expect(
			resolveStep(state({ mailbox: outlook, sources: [bank] })),
		).toBe("filter")
	})

	it("waits for the probe once it went out", () => {
		expect(
			resolveStep(
				state({
					mailbox: gmail,
					sources: [bank],
					forwardingConfirmed: true,
					probeSent: true,
				}),
			),
		).toBe("verify")
	})

	it("is done once the probe connected the mailbox", () => {
		const connected = {
			...gmail,
			state: "Connected",
		} as ConnectedMailbox
		expect(
			resolveStep(
				state({ mailbox: connected, sources: [bank] }),
			),
		).toBe("done")
	})

	it("has nothing to prove when self-hosted", () => {
		expect(
			resolveStep(
				state({
					selfHosted: true,
					mailbox: gmail,
					sources: [bank],
				}),
			),
		).toBe("done")
	})
})

describe("stepsFor", () => {
	it("shows Google's confirmation only for Gmail", () => {
		expect(stepsFor(false, "Gmail")).toContain("forward")
		expect(stepsFor(false, "Sieve")).not.toContain("forward")
		expect(stepsFor(true, "Gmail")).toEqual([
			"email",
			"banks",
			"done",
		])
	})
})
