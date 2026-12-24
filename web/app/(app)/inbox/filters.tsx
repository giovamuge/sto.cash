import Link from "next/link"
import { getTranslations } from "next-intl/server"

import type { Mailbox } from "@/app/(app)/inbox/mailbox-list"
import { MailPart } from "@/components/mail/parts"
import { pillClasses, segmentedClasses } from "@/components/ui/pill"
import { INBOX_GROUPS, type InboxGroup } from "@/lib/mailboxes/inbox"
import { inboxUrl } from "@/lib/mailboxes/inbox-url"

/** What became of a message, with how many of the page being read did. */
export async function ViewFilter({
	view,
	mailbox,
	total,
	counts,
}: {
	view?: InboxGroup
	mailbox?: string
	total: number
	counts: ReadonlyMap<InboxGroup, number>
}) {
	const t = await getTranslations("inboxPage")

	return (
		<MailPart className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2.5">
			<h2 className="text-title font-bold">{t("listTitle")}</h2>
			<nav
				aria-label={t("viewLabel")}
				className={segmentedClasses()}
			>
				{[undefined, ...INBOX_GROUPS].map((group) => (
					<Link
						key={group ?? "all"}
						href={inboxUrl({
							view: group,
							mailbox,
						})}
						aria-current={
							group === view ? "page" : undefined
						}
						className={pillClasses({
							selected: group === view,
							className: "py-1",
						})}
					>
						{t(`view.${group ?? "all"}`)}{" "}
						<span className="font-normal text-ink-600">
							{group ? (counts.get(group) ?? 0) : total}
						</span>
					</Link>
				))}
			</nav>
		</MailPart>
	)
}

/** One email at a time; nothing to choose with a single one. */
export async function MailboxFilter({
	mailboxes,
	view,
	only,
}: {
	mailboxes: readonly Mailbox[]
	view?: InboxGroup
	only?: string
}) {
	const t = await getTranslations("inboxPage")

	if (mailboxes.length < 2) {
		return null
	}

	return (
		<nav
			aria-label={t("filter")}
			className="flex flex-wrap gap-2 pb-3"
		>
			<Link
				href={inboxUrl({ view })}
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
					href={inboxUrl({
						view,
						mailbox: mailbox.id,
					})}
					aria-current={
						only === mailbox.id ? "page" : undefined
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
	)
}
