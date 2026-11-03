import { describe, expect, it } from "vitest"

import {
	resolveStep,
	stepsFor,
	type ConnectState,
} from "@/app/(app)/inbox/connect/resolve-step"
import type { ConnectedMailbox } from "@/lib/api/types"

const gmail = {
	id: "m1",
	provider: "Gmail",
	method: "Forwarding",
	state: "Pending",
} as ConnectedMailbox

function state(overrides: Partial<ConnectState>): ConnectState {
	return {
		selfHosted: false,
		mailbox: gmail,
		forwardingConfirmed: false,
		probeSent: false,
		...overrides,
	}
}

describe("resolveStep", () => {
	it("asks for the email first", () => {
		expect(resolveStep(state({ mailbox: null }))).toBe("email")
	})

	it("goes to Google's confirmation with no bank chosen", () => {
		expect(resolveStep(state({}))).toBe("forward")
	})

	it("goes to the filter once forwarding is confirmed", () => {
		expect(
			resolveStep(state({ forwardingConfirmed: true })),
		).toBe("filter")
	})

	it("skips Google's confirmation for other providers", () => {
		expect(
			resolveStep(
				state({ mailbox: { ...gmail, provider: "Sieve" } }),
			),
		).toBe("filter")
	})

	it("waits for the probe once it went out", () => {
		expect(
			resolveStep(
				state({ forwardingConfirmed: true, probeSent: true }),
			),
		).toBe("verify")
	})

	it("is done once the email is connected", () => {
		expect(
			resolveStep(
				state({ mailbox: { ...gmail, state: "Connected" } }),
			),
		).toBe("done")
	})

	it("is done at once when self-hosted or direct", () => {
		expect(resolveStep(state({ selfHosted: true }))).toBe("done")
		expect(
			resolveStep(
				state({ mailbox: { ...gmail, method: "Direct" } }),
			),
		).toBe("done")
	})
})

describe("stepsFor", () => {
	it("has no bank step", () => {
		expect(stepsFor(false, "Gmail")).toEqual([
			"email",
			"forward",
			"filter",
			"verify",
		])
		expect(stepsFor(false, "Sieve")).toEqual([
			"email",
			"filter",
			"verify",
		])
		expect(stepsFor(true, "Gmail")).toEqual(["email", "done"])
	})
})
