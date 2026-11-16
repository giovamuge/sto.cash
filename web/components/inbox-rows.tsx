import { getTranslations } from "next-intl/server"

import { MailRowLink } from "@/components/mail/parts"
import { StatusLabel, type StatusTone } from "@/components/ui/badge"
import { RowIcon } from "@/components/ui/section-parts"
import { formatAge } from "@/lib/age"
import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	InboxEntry,
	NotificationSource,
} from "@/lib/api/types"
import { isUnrecognised, verdictOf } from "@/lib/mailboxes/inbox"
import { linkIndex } from "@/lib/mailboxes/links"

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

/**
 * The messages themselves, newest first as given: a row each, linking to the
 * message. Shared by one email's inbox and the page that lists every email's
 * together, which names the email on each row.
 *
 * A message's text is never shown here: only a provider's message keeps one,
 * and it is untrusted — its From header can be forged — so the message page
 * shows it as plain text.
 */
export async function InboxRows({
	rows,
	sources,
	accounts,
	showMailbox = false,
}: {
	rows: readonly InboxRow[]
	/** The bank senders, to tell a known sender from a stray one. */
	sources: readonly NotificationSource[]
	/** The accounts those senders report on, which is how a message is named. */
	accounts: readonly PayoutAccount[]
	showMailbox?: boolean
}) {
	const t = await getTranslations("inbox")
	const age = await getTranslations("age")
	const common = await getTranslations("common")
	const links = linkIndex({ accounts, sources })

	return (
		<ul>
			{rows.map((row) => {
				const { entry, mailbox } = row
				const look = lookOf(
					row,
					isUnrecognised(
						entry,
						links.sourcesOn(mailbox.id),
					),
					t,
				)
				const origin = [
					showMailbox ? mailbox.address : null,
					accountsOf(entry, links),
					entry.from,
				]
					.filter(Boolean)
					.join(" · ")
				const subject = entry.subject ?? t("noSubject")

				return (
					<li key={entry.id}>
						<MailRowLink
							href={messageHref(row)}
							aria-label={common("named", {
								label: t("open"),
								name: subject,
							})}
						>
							<RowIcon tone={look.tile}>
								{look.glyph}
							</RowIcon>
							<span className="min-w-0 flex-1">
								<span className="block truncate text-lead font-bold">
									{subject}
								</span>
								<span className="block truncate text-xs text-ink-600">
									{origin}
								</span>
							</span>
							<span className="flex flex-col items-end">
								<span className="whitespace-nowrap text-xs text-ink-600">
									{t("ago", {
										age: formatAge(
											age,
											entry.receivedAt,
										),
									})}
								</span>
								<StatusLabel
									tone={look.tone}
									className="text-xs"
								>
									{look.label}
								</StatusLabel>
							</span>
							<span
								aria-hidden="true"
								className="font-bold text-ink-600"
							>
								›
							</span>
						</MailRowLink>
					</li>
				)
			})}
		</ul>
	)
}

/**
 * The accounts a message reports on, by name: the owner thinks in accounts,
 * and a bank's notice rarely says which of its accounts it means, so every
 * account sharing the sender is named.
 */
function accountsOf(
	entry: InboxEntry,
	links: ReturnType<typeof linkIndex>,
) {
	if (!entry.notificationSourceId) {
		return null
	}
	const names = links
		.accountsOf(entry.notificationSourceId)
		.map((account) => account.displayName)
	return names.length > 0 ? names.join(", ") : null
}
