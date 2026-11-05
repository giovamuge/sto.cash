import Link from "next/link"
import { getTranslations } from "next-intl/server"

import {
	EmptyState,
	SectionNote,
} from "@/components/ui/section-parts"
import { MailboxList } from "@/app/(app)/inbox/mailbox-list"
import { InboxRows, type InboxRow } from "@/components/inbox-rows"
import { PollStatus } from "@/components/poll-status"
import { ButtonLink } from "@/components/ui/button"
import { pillClasses } from "@/components/ui/pill"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { LoadFailed } from "@/components/ui/load-failed"
import { Section } from "@/components/ui/section"
import { PageLinks } from "@/components/page-links"
import {
	listConnectedMailboxes,
	listInbox,
} from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"

/**
 * The owner's mail, in one place: the mailboxes connected to sto.cash, with the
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
	searchParams: Promise<{ mailbox?: string; cursor?: string }>
}) {
	const t = await getTranslations("inboxPage")
	const inbox = await getTranslations("inbox")
	const tMailbox = await getTranslations("email")
	const { mailbox: asked, cursor } = await searchParams

	// The mailboxes are what the page is about: if they cannot be read, the
	// error page says so (and offers to retry) rather than "none connected".
	// The other two only name senders and accounts.
	const [mailboxes, sources, accounts] = await Promise.all([
		listConnectedMailboxes(),
		listNotificationSources().catch(() => []),
		listPayoutAccounts().catch(() => []),
	])
	// Only a mailbox of the owner's narrows the list; anything else is "all".
	const only = mailboxes.find((mailbox) => mailbox.id === asked)?.id
	const shown = mailboxes.filter(
		(mailbox) => !only || mailbox.id === only,
	)
	// One paged read for all of them, newest first, ordered by the API.
	const page = await listInbox({ mailbox: only, cursor }).catch(
		() => null,
	)
	const unreadable = page === null
	const byId = new Map(
		mailboxes.map((mailbox) => [mailbox.id, mailbox]),
	)
	const rows: InboxRow[] = (page?.items ?? []).flatMap((entry) => {
		const mailbox = byId.get(entry.connectedMailboxId)
		return mailbox ? [{ entry, mailbox }] : []
	})

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={
					<div className="flex flex-wrap items-center gap-3">
						<PollStatus />
						<ButtonLink href="/inbox/connect" size="lg">
							+ {tMailbox("connect")}
						</ButtonLink>
					</div>
				}
			/>

			<PageBody>
				<Section title={tMailbox("listTitle").toUpperCase()}>
					{mailboxes.length === 0 ? (
						<EmptyState
							action={
								<ButtonLink
									href="/inbox/connect"
									aria-label={t("connect")}
								>
									+ {tMailbox("connect")}
								</ButtonLink>
							}
						>
							{tMailbox("empty")}
						</EmptyState>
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
						<SectionNote>{inbox("privacy")}</SectionNote>
					</Section>
				)}
				{page ? (
					<PageLinks
						next={page.next}
						paged={Boolean(cursor)}
						href={(next) => {
							const query = new URLSearchParams()
							if (only) {
								query.set("mailbox", only)
							}
							if (next) {
								query.set("cursor", next)
							}
							const text = query.toString()
							return text ? `/inbox?${text}` : "/inbox"
						}}
					/>
				) : null}
			</PageBody>
		</>
	)
}
