import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { PollStatus } from "@/components/poll-status"
import { BankStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { bankStatus } from "@/lib/mailboxes/bank-status"

/**
 * The banks sto.cash watches for money arriving. A bank is linked to the email
 * it writes to rather than kept inside it: each row says which email, which
 * account, and whether the bank's own mail has come through yet.
 */
export default async function BanksPage() {
	const t = await getTranslations("banks")

	const [sources, mailboxes, accounts] = await Promise.all([
		listNotificationSources(),
		listConnectedMailboxes().catch(() => []),
		listPayoutAccounts().catch(() => []),
	])
	const mailboxOf = new Map(
		mailboxes.map((mailbox) => [mailbox.id, mailbox]),
	)
	const accountName = new Map(
		accounts.map((account) => [account.id, account.displayName]),
	)

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={
					<div className="flex flex-wrap items-center gap-3">
						<PollStatus />
						<ButtonLink
							href="/email"
							variant="outline"
							size="lg"
						>
							{t("emails")}
						</ButtonLink>
						<ButtonLink href="/banks/add" size="lg">
							+ {t("add")}
						</ButtonLink>
					</div>
				}
			/>

			<PageBody>
				<Section title={t("listTitle").toUpperCase()}>
					{sources.length === 0 ? (
						<div className="flex flex-col items-center gap-3 px-4 py-10 text-center">
							<p className="max-w-[52ch] text-sm">
								{t("empty")}
							</p>
							<ButtonLink href="/banks/add">
								+ {t("add")}
							</ButtonLink>
						</div>
					) : (
						<ul>
							{sources.map((source) => {
								const mailbox = mailboxOf.get(
									source.connectedMailboxId,
								)
								const status = bankStatus(
									source,
									mailbox,
								)
								return (
									<li
										key={source.id}
										className="flex flex-wrap items-center gap-3 border-b border-paper-300 px-4 py-3 last:border-b-0"
									>
										<div className="min-w-0 flex-1">
											<Link
												href={`/banks/${source.id}`}
												className="block truncate text-sm font-bold no-underline"
											>
												{source.displayName}
											</Link>
											<div className="truncate text-xs text-ink-600">
												{[
													mailbox?.address,
													source.payoutAccountId
														? accountName.get(
																source.payoutAccountId,
															)
														: null,
												]
													.filter(Boolean)
													.join(" · ")}
											</div>
										</div>
										<BankStatusBadge
											status={status}
											label={t(
												`status.${status}`,
											)}
										/>
										{status === "setup" &&
										mailbox ? (
											<ButtonLink
												href={`/email/connect?mailbox=${mailbox.id}`}
												variant="honey"
												size="xs"
												aria-label={t(
													"finishFor",
													{
														bank: source.displayName,
													},
												)}
											>
												{t("finish")} →
											</ButtonLink>
										) : null}
									</li>
								)
							})}
						</ul>
					)}
				</Section>
			</PageBody>
		</>
	)
}
