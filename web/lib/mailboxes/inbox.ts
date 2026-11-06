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
 * Whether a From address is traffic for a sender pattern: a port of
 * NotificationSource.MatchesSender, which the API applies to every message.
 *
 * Anchored, not a substring. "@intesasanpaolo.com" must not match
 * "noreply@intesasanpaolo.com.attacker.tld" — a domain anybody can register —
 * so the pattern is compared with the address's own domain as a whole label,
 * or with the whole address when the pattern names one. The phone's twin is
 * SenderMatch.cs, tested with the same cases.
 */
export function matchesSender(
	pattern: string,
	from: string,
): boolean {
	const address = from.trim()
	const wanted = pattern.trim()
	const at = address.lastIndexOf("@")

	if (address === "" || wanted === "" || at < 0) {
		return false
	}

	// A pattern carrying a local part ("service@paypal.com") names one
	// address and matches nothing else.
	const patternAt = wanted.lastIndexOf("@")
	if (patternAt > 0) {
		return wanted.toLowerCase() === address.toLowerCase()
	}

	return domainMatches(
		address.slice(at + 1),
		patternAt === 0 ? wanted.slice(1) : wanted,
	)
}

/**
 * The domain itself, or a subdomain of it — a bank really does send from
 * notifiche.bank.example — but only at a label boundary, so "notbank.example"
 * and "bank.example.attacker.tld" both miss.
 */
function domainMatches(domain: string, pattern: string): boolean {
	if (pattern === "") {
		return false
	}

	const have = domain.toLowerCase()
	const want = pattern.toLowerCase()
	if (have === want) {
		return true
	}

	const boundary = have.length - want.length - 1
	return (
		boundary > 0 &&
		have[boundary] === "." &&
		have.slice(boundary + 1) === want
	)
}

/**
 * A bank notice from a sender no account's bank writes from. Entries recorded
 * before the source was tracked carry no id either, so a sender that still
 * matches one of the banks is not flagged. `sources` are the senders of the
 * mailbox the message reached — another mailbox's banks say nothing about it.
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

	return !sources.some((source) =>
		matchesSender(source.senderPattern, entry.from),
	)
}

/** The views of the inbox list: what the owner filters a message by. */
export type InboxGroup = "payments" | "review" | "ignored" | "setup"

export const INBOX_GROUPS: readonly InboxGroup[] = [
	"payments",
	"review",
	"ignored",
	"setup",
]

/**
 * Which view a message belongs to: a payment it settled, one waiting for the
 * owner, the set-up traffic (Google's confirmation, the forwarding test), or
 * everything else, which StoCash left alone.
 */
export function groupOf(
	entry: Pick<InboxEntry, "kind" | "outcome">,
): InboxGroup {
	const verdict = verdictOf(entry)
	if (verdict === "settled") {
		return "payments"
	}
	if (verdict === "review") {
		return "review"
	}
	if (
		entry.kind === "ProviderMessage" ||
		entry.kind === "VerificationProbe"
	) {
		return "setup"
	}
	return "ignored"
}
