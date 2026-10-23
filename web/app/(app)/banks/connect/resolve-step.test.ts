import { describe, expect, it } from "vitest"

import {
	resolveStep,
	stepsFor,
	type ConnectState,
} from "@/app/(app)/banks/connect/resolve-step"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"

const gmail = {
	id: "m1",
	provider: "Gmail",
	state: "Pending",
} as ConnectedMailbox

const source = (state: NotificationSource["state"]) =>
	({ id: "s1", state }) as NotificationSource

function state(overrides: Partial<ConnectState>): ConnectState {
	return {
		selfHosted: false,
		mailbox: null,
		source: null,
		forwardingConfirmed: false,
		probeSent: false,
		...overrides,
	}
}

describe("resolveStep", () => {
	it("starts by asking which mailbox", () => {
		expect(resolveStep(state({}))).toBe("email")
	})

	it("stops a new Gmail mailbox at Google's forwarding confirmation", () => {
		expect(resolveStep(state({ mailbox: gmail }))).toBe("forward")
	})

	it("moves on once the user has pasted the code", () => {
		expect(
			resolveStep(
				state({ mailbox: gmail, forwardingConfirmed: true }),
			),
		).toBe("bank")
	})

	it("skips the confirmation for a mailbox that already carried a probe", () => {
		expect(
			resolveStep(
				state({ mailbox: { ...gmail, state: "Connected" } }),
			),
		).toBe("bank")
	})

	it("never asks a Sieve or self-hosted user about Google", () => {
		expect(
			resolveStep(
				state({ mailbox: { ...gmail, provider: "Sieve" } }),
			),
		).toBe("bank")
		expect(
			resolveStep(state({ mailbox: gmail, selfHosted: true })),
		).toBe("bank")
	})

	it("walks a pending source through filter, then verification", () => {
		expect(
			resolveStep(
				state({ mailbox: gmail, source: source("Pending") }),
			),
		).toBe("filter")
		expect(
			resolveStep(
				state({
					mailbox: gmail,
					source: source("Pending"),
					probeSent: true,
				}),
			),
		).toBe("verify")
	})

	it("finishes once the probe came back", () => {
		expect(
			resolveStep(
				state({
					mailbox: gmail,
					source: source("Connected"),
				}),
			),
		).toBe("done")
	})
})

describe("a direct connection", () => {
	const direct = {
		...gmail,
		method: "Direct",
		state: "Connected",
	} as ConnectedMailbox

	it("goes straight from the mailbox to the bank, then is done", () => {
		expect(resolveStep(state({ mailbox: direct }))).toBe("bank")
		expect(
			resolveStep(
				state({
					mailbox: direct,
					source: source("Connected"),
				}),
			),
		).toBe("done")
	})

	it("shows no forwarding, filter or check steps", () => {
		expect(stepsFor(false, "Manual", true)).toEqual([
			"email",
			"bank",
			"done",
		])
	})
})

describe("stepsFor", () => {
	it("shows Google's step only to Gmail users", () => {
		expect(stepsFor(false, "Gmail")).toContain("forward")
		expect(stepsFor(false, "Sieve")).not.toContain("forward")
		expect(stepsFor(true, "Gmail")).toEqual([
			"email",
			"bank",
			"done",
		])
	})
})
