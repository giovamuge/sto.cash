import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { InboxRows, type InboxRow } from "@/components/inbox-rows"
import {
	MailPart,
	MailSection,
	underlineLink,
} from "@/components/mail/parts"
import { connectUrl } from "@/lib/mailboxes/connect-url"
import { PageLinks } from "@/components/page-links"
import { StatusLabel } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { LoadFailed } from "@/components/ui/load-failed"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { pillClasses, segmentedClasses } from "@/components/ui/pill"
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

	const hrefFor = (next: {
		view?: string
		mailbox?: string
		cursor?: string
	}) => {
		const query = new URLSearchParams()
		if (next.mailbox) {
			query.set("mailbox", next.mailbox)
		}
		if (next.view) {
			query.set("view", next.view)
		}
		if (next.cursor) {
			query.set("cursor", next.cursor)
		}
		const text = query.toString()
		return text ? `/inbox?${text}` : "/inbox"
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
						<ul>
							{mailboxes.map((mailbox) => (
								<li
									key={mailbox.id}
									className="flex flex-wrap items-center gap-x-4 gap-y-1.5 border-b-1.5 border-paper-300 py-3 last:border-b-0"
								>
									<span className="min-w-0 flex-1 basis-56">
										<span className="block break-all font-mono text-body font-bold">
											{mailbox.ingestAddress ??
												mailbox.address}
										</span>
										<StatusLabel
											tone={
												mailbox.state ===
												"Connected"
													? "paid"
													: mailbox.state ===
														  "Pending"
														? "pending"
														: "closed"
											}
											className="text-xs font-semibold text-ink-700"
										>
											{mailboxes.length > 1
												? `${mailbox.address} · `
												: null}
											{tMailbox(
												`state.${mailbox.state}`,
											)}
										</StatusLabel>
									</span>
									<span className="flex shrink-0 gap-x-4">
										{mailbox.method ===
											"Forwarding" &&
										mailbox.state ===
											"Pending" ? (
											<Link
												href={connectUrl({
													mailbox:
														mailbox.id,
												})}
												className={
													underlineLink
												}
												aria-label={tMailbox(
													"resumeFor",
													{
														address:
															mailbox.address,
													},
												)}
											>
												{tMailbox("resume")} ›
											</Link>
										) : null}
										<Link
											href={`/inbox/${mailbox.id}`}
											className={underlineLink}
											aria-label={t(
												"manageFor",
												{
													address:
														mailbox.address,
												},
											)}
										>
											{t("manage")} ›
										</Link>
									</span>
								</li>
							))}
						</ul>

						<MailPart className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2.5">
							<h2 className="text-title font-bold">
								{t("listTitle")}
							</h2>
							<nav
								aria-label={t("viewLabel")}
								className={segmentedClasses()}
							>
								{[undefined, ...INBOX_GROUPS].map(
									(group) => (
										<Link
											key={group ?? "all"}
											href={hrefFor({
												view: group,
												mailbox: only,
											})}
											aria-current={
												group === view
													? "page"
													: undefined
											}
											className={pillClasses({
												selected:
													group === view,
												className: "py-1",
											})}
										>
											{t(
												`view.${group ?? "all"}`,
											)}{" "}
											<span className="font-normal text-ink-600">
												{group
													? (counts.get(
															group,
														) ?? 0)
													: rows.length}
											</span>
										</Link>
									),
								)}
							</nav>
						</MailPart>

						{mailboxes.length > 1 ? (
							<nav
								aria-label={t("filter")}
								className="flex flex-wrap gap-2 pb-3"
							>
								<Link
									href={hrefFor({ view })}
									aria-current={
										only ? undefined : "page"
									}
									className={pillClasses({
										selected: !only,
									})}
								>
									{t("all")}
								</Link>
								{mailboxes.map((mailbox) => (
									<Link
										key={mailbox.id}
										href={hrefFor({
											view,
											mailbox: mailbox.id,
										})}
										aria-current={
											only === mailbox.id
												? "page"
												: undefined
										}
										className={pillClasses({
											selected:
												only === mailbox.id,
											className:
												"max-w-full truncate",
										})}
									>
										{mailbox.address}
									</Link>
								))}
							</nav>
						) : null}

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
							hrefFor({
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
