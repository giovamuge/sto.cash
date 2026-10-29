import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"

/**
 * Where a user is in connecting an email, worked out from what the server
 * already knows rather than from anything the browser remembered. Leaving
 * halfway and coming back — from "Resume" on the email's card, days later —
 * lands on the same step, because the step is a function of the data.
 *
 * Banks come before forwarding so the first filter is complete: imported
 * once, it carries every bank chosen, and the probe that comes back through
 * it connects the mailbox and all of them. Google's confirmation must come
 * before the filter, because Gmail forwards nothing to an unconfirmed address.
 */
export type ConnectStep =
	"email" | "banks" | "forward" | "filter" | "verify" | "done"

export type ConnectState = {
	selfHosted: boolean
	mailbox: ConnectedMailbox | null
	/** The banks on this mailbox. */
	sources: readonly NotificationSource[]
	/** The user said they confirmed on Google; nothing on our side can tell. */
	forwardingConfirmed: boolean
	/** The user said the filter is imported and a probe went out. */
	probeSent: boolean
}

export function resolveStep(state: ConnectState): ConnectStep {
	const { mailbox } = state

	if (!mailbox) {
		return "email"
	}

	if (state.sources.length === 0) {
		return "banks"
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
		return ["email", "banks", "done"]
	}

	return provider === "Gmail"
		? ["email", "banks", "forward", "filter", "verify"]
		: ["email", "banks", "filter", "verify"]
}
