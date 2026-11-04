import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { MailboxList } from "@/app/(app)/inbox/mailbox-list"
import { InboxRows, type InboxRow } from "@/components/mailbox-inbox"
import { PollStatus } from "@/components/poll-status"
import { ButtonLink } from "@/components/ui/button"
import { pillClasses } from "@/components/ui/pill"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { LoadFailed } from "@/components/ui/load-failed"
import { Section } from "@/components/ui/section"
import {
	getMailboxInbox,
	listConnectedMailboxes,
} from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"

/**
 * The owner's mail, in one place: the emails connected to sto.cash, with the
 * way to connect another — the forwarding setup — and below them everything
 * forwarded, from every email, newest first, to check for themselves what
 * arrived and what became of it. One email at a time when there are several.
 *
 * Only what the inbox keeps is shown: sender, subject, date and outcome. A
 * bank notice's text is never stored, so it cannot be shown either.
 */
export default async function InboxPage({
	searchParams,
}: {
	searchParams: Promise<{ mailbox?: string }>
}) {
	const t = await getTranslations("inboxPage")
	const inbox = await getTranslations("inbox")
	const email = await getTranslations("email")
	const { mailbox: only } = await searchParams

	// The emails are what the page is about: if they cannot be read, the
	// error page says so (and offers to retry) rather than "none connected".
	// The other two only name senders and accounts.
	const [mailboxes, sources, accounts] = await Promise.all([
		listConnectedMailboxes(),
		listNotificationSources().catch(() => []),
		listPayoutAccounts().catch(() => []),
	])
	const shown = mailboxes.filter(
		(mailbox) => !only || mailbox.id === only,
	)
	const inboxes = await Promise.all(
		shown.map((mailbox) =>
			getMailboxInbox(mailbox.id).then(
				(entries) =>
					entries.map((entry) => ({ entry, mailbox })),
				() => null,
			),
		),
	)
	const unreadable = inboxes.some((inbox) => inbox === null)
	const rows: InboxRow[] = inboxes
		.flatMap((inbox) => inbox ?? [])
		.sort((left, right) =>
			right.entry.receivedAt.localeCompare(
				left.entry.receivedAt,
			),
		)

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={
					<div className="flex flex-wrap items-center gap-3">
						<PollStatus />
						<ButtonLink href="/inbox/connect" size="lg">
							+ {email("connect")}
						</ButtonLink>
					</div>
				}
			/>

			<PageBody>
				<Section title={email("listTitle").toUpperCase()}>
					{mailboxes.length === 0 ? (
						<div className="flex flex-col items-center gap-3 px-4 py-10 text-center">
							<p className="max-w-[52ch] text-sm">
								{email("empty")}
							</p>
							<ButtonLink
								href="/inbox/connect"
								aria-label={t("connect")}
							>
								+ {email("connect")}
							</ButtonLink>
						</div>
					) : (
						<MailboxList
							mailboxes={mailboxes}
							sources={sources}
							accounts={accounts}
						/>
					)}
				</Section>

				{mailboxes.length > 1 ? (
					<nav
						aria-label={t("filter")}
						className="flex flex-wrap gap-2"
					>
						<Link
							href="/inbox"
							aria-current={only ? undefined : "page"}
							className={pillClasses({
								selected: !only,
							})}
						>
							{t("all")}
						</Link>
						{mailboxes.map((mailbox) => (
							<Link
								key={mailbox.id}
								href={`/inbox?mailbox=${mailbox.id}`}
								aria-current={
									only === mailbox.id
										? "page"
										: undefined
								}
								className={pillClasses({
									selected: only === mailbox.id,
									className: "max-w-full truncate",
								})}
							>
								{mailbox.address}
							</Link>
						))}
					</nav>
				) : null}

				{mailboxes.length === 0 ? null : (
					<Section
						title={t("listTitle").toUpperCase()}
						aside={
							<span className="font-normal">
								{inbox("count", {
									count: rows.length,
								})}
							</span>
						}
					>
						{unreadable ? <LoadFailed /> : null}
						{rows.length === 0 && !unreadable ? (
							<p className="p-4 text-xs text-ink-700">
								{t("empty")}
							</p>
						) : (
							<InboxRows
								rows={rows}
								sources={sources}
								accounts={accounts}
								showMailbox={shown.length > 1}
							/>
						)}
						<p className="border-t-2 border-dashed border-paper-400 px-4 py-2 text-xs text-ink-700">
							{inbox("privacy")}
						</p>
					</Section>
				)}
			</PageBody>
		</>
	)
}
