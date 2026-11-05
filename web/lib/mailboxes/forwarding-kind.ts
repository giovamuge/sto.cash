import type { ConnectedMailbox, FilterFormat } from "@/lib/api/types"

/**
 * How the owner sets up forwarding, which is a different walk per provider:
 * Gmail confirms the destination and imports a file, Outlook has its own rule
 * editor and no confirmation, Sieve takes a script, and anything else gets the
 * criteria in words.
 *
 * Outlook is not a filter format: the API stores it as Manual, and the kind is
 * read back from the address, so a resumed setup lands on the same guide.
 */
export type ForwardingKind = "Gmail" | "Outlook" | "Other" | "Sieve"

export const FORWARDING_KINDS: readonly ForwardingKind[] = [
	"Gmail",
	"Outlook",
	"Other",
	"Sieve",
]

const GMAIL = new Set(["gmail.com", "googlemail.com"])
const OUTLOOK = new Set([
	"outlook.com",
	"outlook.it",
	"hotmail.com",
	"hotmail.it",
	"live.com",
	"live.it",
	"msn.com",
])

function domainOf(address: string) {
	return address.trim().toLowerCase().split("@")[1] ?? ""
}

/**
 * The likeliest kind for an address. Only a guess: a Google Workspace or
 * Microsoft 365 address on a company domain looks like "Other", which is why
 * the owner can change it.
 */
export function guessForwardingKind(address: string): ForwardingKind {
	const domain = domainOf(address)
	if (GMAIL.has(domain)) {
		return "Gmail"
	}
	return OUTLOOK.has(domain) ? "Outlook" : "Other"
}

export function filterFormatOf(kind: ForwardingKind): FilterFormat {
	return kind === "Gmail" || kind === "Sieve" ? kind : "Manual"
}

/** The kind a mailbox was set up as, recovered from what the API stored. */
export function forwardingKindOf(
	mailbox: Pick<ConnectedMailbox, "address" | "provider">,
): ForwardingKind {
	if (mailbox.provider !== "Manual") {
		return mailbox.provider
	}
	return guessForwardingKind(mailbox.address) === "Outlook"
		? "Outlook"
		: "Other"
}
