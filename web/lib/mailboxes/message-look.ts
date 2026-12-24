import { getTranslations } from "next-intl/server"

import { type StatusTone } from "@/components/ui/badge"
import type { ConnectedMailbox, InboxEntry } from "@/lib/api/types"
import { verdictOf } from "@/lib/mailboxes/inbox"

type Mailbox = Pick<
	ConnectedMailbox,
	"id" | "address" | "ingestAddress" | "forwardingConfirmationUrl"
>

/** One message, with the email it reached. */
export type InboxRow = { entry: InboxEntry; mailbox: Mailbox }

type Translate = Awaited<ReturnType<typeof getTranslations<"inbox">>>

type Look = {
	glyph: string
	tile: "honey" | "moss" | "violet" | "tangerine" | "paper"
	tone: StatusTone
	label: string
}

/** The address of one message: its page, which is where its text is read. */
export function messageHref(row: InboxRow) {
	return `/inbox/${row.mailbox.id}/messages/${row.entry.id}`
}

/**
 * How a message looks in a list: the glyph on its tile, and the dot and label
 * that say what StoCash did with it. A notice from a sender none of the
 * owner's banks writes from says so, since that is a filter catching the
 * wrong mail.
 */
export function lookOf(
	{ entry, mailbox }: InboxRow,
	unknownSender: boolean,
	t: Translate,
): Look {
	if (unknownSender) {
		return {
			glyph: "?",
			tile: "paper",
			tone: "review",
			label: t("unknownSender"),
		}
	}
	const verdict = verdictOf(entry)
	if (verdict === "settled") {
		return {
			glyph: "€",
			tile: "moss",
			tone: "paid",
			label: t("outcome.settled"),
		}
	}
	if (verdict === "review") {
		return {
			glyph: "!",
			tile: "tangerine",
			tone: "review",
			label: t("outcome.review"),
		}
	}
	if (entry.kind === "ProviderMessage") {
		return {
			glyph: "✓",
			tile: "honey",
			tone: "pending",
			label: mailbox.forwardingConfirmationUrl
				? t("kind.approve")
				: t("kind.ProviderMessage"),
		}
	}
	if (entry.kind === "VerificationProbe") {
		return {
			glyph: "#",
			tile: "violet",
			tone: "paid",
			label: t("kind.VerificationProbe"),
		}
	}
	return {
		glyph: "?",
		tile: "paper",
		tone: "closed",
		label: verdict
			? t(`outcome.${verdict}`)
			: t("kind.Unreadable"),
	}
}
