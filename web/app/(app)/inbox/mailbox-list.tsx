import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { ConnectionStateBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"

/**
 * The emails whose notifications reach sto.cash, at the top of the inbox.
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

	return (
		<ul>
			{mailboxes.map((mailbox) => {
				const linked = accounts.filter((account) =>
					sources.some(
						(source) =>
							source.id ===
								account.notificationSourceId &&
							source.connectedMailboxId === mailbox.id,
					),
				).length
				const unfinished =
					mailbox.method === "Forwarding" &&
					mailbox.state === "Pending"

				return (
					<li
						key={mailbox.id}
						className="flex flex-wrap items-center gap-3 border-b border-paper-300 px-4 py-3 last:border-b-0"
					>
						<div className="min-w-0 flex-1">
							<Link
								href={`/inbox/${mailbox.id}`}
								className="block truncate text-sm font-bold no-underline"
							>
								{mailbox.address}
							</Link>
							<div className="truncate text-xs text-ink-600">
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
								href={`/inbox/connect?mailbox=${mailbox.id}`}
								variant="honey"
								size="xs"
								aria-label={t("resumeFor", {
									address: mailbox.address,
								})}
							>
								{t("resume")} →
							</ButtonLink>
						) : null}
					</li>
				)
			})}
		</ul>
	)
}
