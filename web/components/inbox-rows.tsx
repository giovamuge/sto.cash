import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"
import { StatusLabel, type StatusTone } from "@/components/ui/badge"
import {
	RowIcon,
	SectionRow,
} from "@/components/ui/section-parts"
import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	InboxEntry,
	NotificationSource,
} from "@/lib/api/types"
import { formatMoment } from "@/lib/format"
import { isUnrecognised, verdictOf } from "@/lib/mailboxes/inbox"
import { linkIndex } from "@/lib/mailboxes/links"

type Mailbox = Pick<
	ConnectedMailbox,
	"id" | "address" | "ingestAddress" | "forwardingConfirmationUrl"
>

/** One message, with the email it reached. */
export type InboxRow = { entry: InboxEntry; mailbox: Mailbox }

type Translate = Awaited<ReturnType<typeof getTranslations<"inbox">>>

/**
 * The messages themselves, newest first as given. Shared by one email's inbox
 * and the page that lists every email's together, which names the email on
 * each row.
 *
 * A bank notice from a sender none of the owner's banks writes from is
 * flagged: that is a filter catching the wrong mail. A body is only ever a
 * provider's message and is untrusted — its From header can be forged — so it
 * is shown as plain text, and the one link offered is the mailbox's own
 * confirmation URL, which the API accepts only on Google's domains.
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
	const common = await getTranslations("common")
	const format = await getFormatter()
	const links = linkIndex({ accounts, sources })

	return (
		<ul>
			{rows.map(({ entry, mailbox }) => {
				const origin = [
					showMailbox ? mailbox.address : null,
					accountsOf(entry, links),
				]
					.filter(Boolean)
					.join(" · ")
				const verdict = verdictOf(entry)

				return (
					<SectionRow
						as="li"
						key={entry.id}
						className="flex flex-col gap-2"
					>
						<div className="flex items-start gap-3">
							<RowIcon
								tone={
									verdict === "settled"
										? "moss"
										: "paper"
								}
							>
								@
							</RowIcon>
							<div className="min-w-0 flex-1">
								<p className="truncate text-title font-bold">
									{entry.subject ?? t("noSubject")}
								</p>
								<p className="truncate text-meta text-ink-600">
									{origin ? `${origin} · ` : null}
									{entry.from} ·{" "}
									{formatMoment(
										format,
										entry.receivedAt,
										"brief",
									)}
								</p>
							</div>
							<div className="flex flex-col items-end gap-1">
								{isUnrecognised(
									entry,
									links.sourcesOn(mailbox.id),
								) ? (
									<StatusLabel tone="review">
										{t("unknownSender")}
									</StatusLabel>
								) : null}
								<StatusLabel tone={toneOf(verdict)}>
									{label(entry, t)}
								</StatusLabel>
							</div>
						</div>

						{entry.paymentId ? (
							<Link
								href={`/payments/${entry.paymentId}`}
								aria-label={common("named", {
									label: t("openPayment"),
									name: entry.subject ?? entry.from,
								})}
								className="w-fit pl-11 text-meta font-bold"
							>
								{t("openPayment")} ›
							</Link>
						) : null}

						{entry.kind === "ProviderMessage" ? (
							<ProviderMessage
								entry={entry}
								confirmationUrl={
									mailbox.forwardingConfirmationUrl
								}
								t={t}
							/>
						) : null}
					</SectionRow>
				)
			})}
		</ul>
	)
}

function ProviderMessage({
	entry,
	confirmationUrl,
	t,
}: {
	entry: InboxEntry
	confirmationUrl: string | null
	t: Translate
}) {
	return (
		<div className="flex flex-col gap-2">
			{confirmationUrl ? (
				<ButtonLink
					href={confirmationUrl}
					target="_blank"
					rel="noopener noreferrer"
					variant="honey"
					size="sm"
					className="w-fit"
				>
					{t("openConfirmation")} ↗
				</ButtonLink>
			) : null}
			{entry.body ? (
				<details>
					<summary className="cursor-pointer text-meta font-bold">
						{t("readMessage")}
					</summary>
					<p className="mt-2 text-meta text-ink-700">
						{t("untrusted")}
					</p>
					<pre className="mt-2 max-h-80 overflow-auto whitespace-pre-wrap break-words rounded-tile bg-paper-150 p-3.5 font-mono text-meta">
						{entry.body}
					</pre>
				</details>
			) : null}
		</div>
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

function toneOf(verdict: ReturnType<typeof verdictOf>): StatusTone {
	if (verdict === "settled") {
		return "paid"
	}
	if (verdict === "review") {
		return "review"
	}
	return "closed"
}

function label(entry: InboxEntry, t: Translate) {
	const verdict = verdictOf(entry)
	return verdict
		? t(`outcome.${verdict}`)
		: t(
				`kind.${entry.kind as Exclude<InboxEntry["kind"], "Notification">}`,
			)
}
