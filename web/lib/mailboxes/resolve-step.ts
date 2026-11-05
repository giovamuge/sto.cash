import type { ConnectedMailbox } from "@/lib/api/types"

/**
 * The phone's twin is ConnectFlow.cs (StoCash.Mobile.Client/Rules), tested with
 * the same cases: leaving the flow on one and resuming it on the other lands on
 * the same step. Change one, change the other.
 *
 * Where a user is in connecting an email, worked out from what the server
 * already knows rather than from anything the browser remembered. Leaving
 * halfway and coming back — from "Resume" on the email's card, days later —
 * lands on the same step, because the step is a function of the data.
 *
 * The email is connected on its own, before and apart from any account: the
 * forwarding address and its test belong to the email, and accounts are
 * linked to it afterwards, each from its own page. Google's confirmation must
 * come before the filter, because Gmail forwards nothing to an unconfirmed
 * address.
 */
export type ConnectStep =
	"email" | "forward" | "filter" | "verify" | "done"

export type ConnectState = {
	selfHosted: boolean
	mailbox: ConnectedMailbox | null
	/** The user said they confirmed on Google; nothing on our side can tell. */
	forwardingConfirmed: boolean
	/** The user said the filter is in place and a probe went out. */
	probeSent: boolean
}

export function resolveStep(state: ConnectState): ConnectStep {
	const { mailbox } = state

	if (!mailbox) {
		return "email"
	}

	// SelfHosted and a direct connection have no forwarding hop to prove.
	if (
		state.selfHosted ||
		mailbox.method === "Direct" ||
		mailbox.state === "Connected"
	) {
		return "done"
	}

	if (mailbox.provider === "Gmail" && !state.forwardingConfirmed) {
		return "forward"
	}

	return state.probeSent ? "verify" : "filter"
}

/** The steps a given setup goes through, for the progress bar. */
export function stepsFor(
	selfHosted: boolean,
	provider: ConnectedMailbox["provider"] | null,
): readonly ConnectStep[] {
	if (selfHosted) {
		return ["email", "done"]
	}

	return provider === "Gmail"
		? ["email", "forward", "filter", "verify"]
		: ["email", "filter", "verify"]
}
