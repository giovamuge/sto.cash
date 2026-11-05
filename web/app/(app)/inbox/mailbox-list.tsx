import { connectUrl } from "@/lib/mailboxes/connect-url"
import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { linkIndex } from "@/lib/mailboxes/links"
import { RowIcon, SectionRow } from "@/components/ui/section-parts"
import { ConnectionStateBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"

/**
 * The mailboxes whose notifications reach sto.cash, at the top of the inbox.
 * Each opens its own page — address, linked accounts, tools; one still being
 * set up resumes at the step it stopped at, worked out from the server's
 * records.
 */
export async function MailboxList({
	mailboxes,
	sources,
	accounts,
}: {
	mailboxes: readonly ConnectedMailbox[]
	sources: readonly NotificationSource[]
	accounts: readonly PayoutAccount[]
}) {
	const t = await getTranslations("email")
	const links = linkIndex({ accounts, sources })

	return (
		<ul>
			{mailboxes.map((mailbox) => {
				const linked = links.on(mailbox.id).linked.length
				const unfinished =
					mailbox.method === "Forwarding" &&
					mailbox.state === "Pending"

				return (
					<SectionRow
						as="li"
						key={mailbox.id}
						interactive
						className="relative flex flex-wrap items-center gap-3"
					>
						<RowIcon tone="honey">@</RowIcon>
						<div className="min-w-0 flex-1">
							<Link
								href={`/inbox/${mailbox.id}`}
								className="block truncate text-title font-bold no-underline after:absolute after:inset-0"
							>
								{mailbox.address}
							</Link>
							<div className="truncate text-meta text-ink-600">
								{t("accounts", {
									count: linked,
								})}
								{mailbox.method === "Direct"
									? ` · ${t("direct")}`
									: null}
							</div>
						</div>
						<ConnectionStateBadge
							state={mailbox.state}
							label={t(`state.${mailbox.state}`)}
						/>
						{unfinished ? (
							<ButtonLink
								href={connectUrl({
									mailbox: mailbox.id,
								})}
								variant="honey"
								size="xs"
								className="relative z-10"
								aria-label={t("resumeFor", {
									address: mailbox.address,
								})}
							>
								{t("resume")} →
							</ButtonLink>
						) : null}
						<span
							aria-hidden="true"
							className="font-bold text-ink-600"
						>
							›
						</span>
					</SectionRow>
				)
			})}
		</ul>
	)
}
