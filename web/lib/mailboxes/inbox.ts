import type { InboxEntry, NotificationSource } from "@/lib/api/types"

/**
 * What the owner needs to know about a message in the sto.cash inbox, worked
 * out from what ingestion recorded. The rules live here, not in the screens,
 * so the console and the app say the same thing about the same message.
 */

/** Reconciliation outcomes, grouped into what the owner needs to know. */
export type InboxVerdict =
	"settled" | "review" | "notATransaction" | "unmatched"

const OUTCOME: Record<string, InboxVerdict> = {
	Matched: "settled",
	AlreadyPaid: "settled",
	ReviewRequired: "review",
	Ambiguous: "review",
	NotATransaction: "notATransaction",
}

/**
 * What became of a bank notice; null for the other things that reach an
 * inbox (a provider's message, the forwarding test), which have no outcome.
 */
export function verdictOf(
	entry: Pick<InboxEntry, "kind" | "outcome">,
): InboxVerdict | null {
	return entry.kind === "Notification"
		? (OUTCOME[entry.outcome ?? ""] ?? "unmatched")
		: null
}

/**
 * A bank notice from a sender no account's bank writes from. Entries recorded
 * before the source was tracked carry no id either, so a sender that still
 * matches one of the banks by domain is not flagged.
 */
export function isUnrecognised(
	entry: Pick<InboxEntry, "kind" | "from" | "notificationSourceId">,
	sources: readonly Pick<NotificationSource, "senderPattern">[],
): boolean {
	if (
		(entry.kind !== "Notification" &&
			entry.kind !== "Unreadable") ||
		entry.notificationSourceId
	) {
		return false
	}
	const from = entry.from.toLowerCase()
	return !sources.some((source) =>
		from.endsWith(
			source.senderPattern.toLowerCase().replace(/^@/, ""),
		),
	)
}
