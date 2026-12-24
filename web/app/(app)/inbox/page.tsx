import { getTranslations } from "next-intl/server"

import { MailboxFilter, ViewFilter } from "@/app/(app)/inbox/filters"
import { MailboxList } from "@/app/(app)/inbox/mailbox-list"
import { InboxRows } from "@/components/inbox-rows"
import { type InboxRow } from "@/lib/mailboxes/message-look"
import { MailSection } from "@/components/mail/parts"
import { PageLinks } from "@/components/page-links"
import { ButtonLink } from "@/components/ui/button"
import { LoadFailed } from "@/components/ui/load-failed"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { EmptyState } from "@/components/ui/section-parts"
import {
	listConnectedMailboxes,
	listInbox,
} from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import {
	groupOf,
	INBOX_GROUPS,
	type InboxGroup,
} from "@/lib/mailboxes/inbox"
import { inboxUrl } from "@/lib/mailboxes/inbox-url"

/**
 * The owner's mail, in one white section: the address mail is forwarded to on
 * top, and below it everything that arrived — from every email, newest first —
 * with what became of it, so the owner can check for themselves what reached
 * sto.cash. One email at a time when there are several.
 *
 * Only what the inbox keeps is shown: sender, subject, date and outcome. A
 * bank notice's text is never stored, so it cannot be shown either. The counts
 * on the filter are those of the page being read.
 */
export default async function InboxPage({
	searchParams,
}: {
	searchParams: Promise<{
		mailbox?: string
		cursor?: string
		view?: string
	}>
}) {
	const t = await getTranslations("inboxPage")
	const tInbox = await getTranslations("inbox")
	const tMailbox = await getTranslations("email")
	const params = await searchParams

	// The mailboxes are what the page is about: if they cannot be read, the
	// error page says so (and offers to retry) rather than "none connected".
	// The other two only name senders and accounts.
	const [mailboxes, sources, accounts] = await Promise.all([
		listConnectedMailboxes(),
		listNotificationSources().catch(() => []),
		listPayoutAccounts().catch(() => []),
	])
	// Only a mailbox of the owner's narrows the list; anything else is "all".
	const only = mailboxes.find(
		(mailbox) => mailbox.id === params.mailbox,
	)?.id
	const view = INBOX_GROUPS.find((group) => group === params.view)
	const shown = mailboxes.filter(
		(mailbox) => !only || mailbox.id === only,
	)
	// One paged read for all of them, newest first, ordered by the API.
	const page = await listInbox({
		mailbox: only,
		cursor: params.cursor,
	}).catch(() => null)
	const byId = new Map(
		mailboxes.map((mailbox) => [mailbox.id, mailbox]),
	)
	const rows: InboxRow[] = (page?.items ?? []).flatMap((entry) => {
		const mailbox = byId.get(entry.connectedMailboxId)
		return mailbox ? [{ entry, mailbox }] : []
	})
	const visible = view
		? rows.filter((row) => groupOf(row.entry) === view)
		: rows
	const counts = new Map<InboxGroup, number>()
	for (const { entry } of rows) {
		const group = groupOf(entry)
		counts.set(group, (counts.get(group) ?? 0) + 1)
	}

	return (
		<>
			<PageHeader
				title={t("title")}
				aside={
					<ButtonLink href="/inbox/forwarding" size="lg">
						{t("forwarding")}
					</ButtonLink>
				}
			/>

			<PageBody>
				{mailboxes.length === 0 ? (
					<MailSection>
						<EmptyState
							action={
								<ButtonLink href="/inbox/connect">
									+ {tMailbox("connect")}
								</ButtonLink>
							}
						>
							{tMailbox("empty")}
						</EmptyState>
					</MailSection>
				) : (
					<MailSection>
						<MailboxList mailboxes={mailboxes} />
						<ViewFilter
							view={view}
							mailbox={only}
							total={rows.length}
							counts={counts}
						/>
						<MailboxFilter
							mailboxes={mailboxes}
							view={view}
							only={only}
						/>

						{page === null ? <LoadFailed /> : null}
						{page && visible.length === 0 ? (
							<p className="border-t-1.5 border-paper-300 py-6 text-center text-body text-ink-600">
								{rows.length === 0
									? t("empty")
									: t("emptyView")}
							</p>
						) : (
							<InboxRows
								rows={visible}
								sources={sources}
								accounts={accounts}
								showMailbox={shown.length > 1}
							/>
						)}
						<p className="border-t-1.5 border-paper-300 py-2.5 text-meta text-ink-700">
							{tInbox("privacy")}
						</p>
					</MailSection>
				)}
				{page ? (
					<PageLinks
						next={page.next}
						paged={Boolean(params.cursor)}
						href={(next) =>
							inboxUrl({
								view,
								mailbox: only,
								cursor: next,
							})
						}
					/>
				) : null}
			</PageBody>
		</>
	)
}
