import type {
	ConnectedMailbox,
	FilterFormat,
	NotificationSource,
} from "@/lib/api/types"

/**
 * Where a user is in connecting their mail, worked out from what the server
 * already knows rather than from anything the browser remembered. Leaving
 * halfway and coming back — from the "finish" link on an account, days later —
 * lands on the same step, because the step is a function of the data.
 *
 * The order is the one Google imposes, not one we chose: the forwarding
 * address must be confirmed before a filter can forward to it, and the probe
 * only makes sense once a filter exists to carry it.
 */
export type ConnectStep =
	"email" | "forward" | "bank" | "filter" | "verify" | "done"

export type ConnectState = {
	selfHosted: boolean
	mailbox: ConnectedMailbox | null
	source: NotificationSource | null
	/** The user said they pasted Google's code; nothing on our side can tell. */
	forwardingConfirmed: boolean
	/** The user said the filter is imported and a probe went out. */
	probeSent: boolean
}

export function resolveStep(state: ConnectState): ConnectStep {
	const { mailbox, source } = state

	if (!mailbox) {
		return "email"
	}

	if (source && mailbox.method !== "Direct") {
		if (source.state === "Connected") {
			return "done"
		}
		return state.probeSent ? "verify" : "filter"
	}

	// A direct connection was proven by its login: no forwarding, no filter,
	// no probe. Its sources are connected the moment they exist.
	if (mailbox.method === "Direct") {
		return source ? "done" : "bank"
	}

	if (needsForwardingConfirmation(state, mailbox)) {
		return "forward"
	}

	return "bank"
}

/**
 * Only Gmail makes the destination prove itself, and only once per mailbox: a
 * mailbox that already carried a probe through is past it for good.
 */
function needsForwardingConfirmation(
	state: ConnectState,
	mailbox: ConnectedMailbox,
): boolean {
	return (
		!state.selfHosted &&
		mailbox.provider === "Gmail" &&
		mailbox.state !== "Connected" &&
		!state.forwardingConfirmed
	)
}

/** The steps a given setup goes through, for the progress bar. */
export function stepsFor(
	selfHosted: boolean,
	provider: FilterFormat | null,
	direct = false,
): readonly ConnectStep[] {
	if (selfHosted || direct) {
		return ["email", "bank", "done"]
	}

	return provider === "Gmail"
		? ["email", "forward", "bank", "filter", "verify"]
		: ["email", "bank", "filter", "verify"]
}
