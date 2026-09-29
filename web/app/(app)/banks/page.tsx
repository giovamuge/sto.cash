import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { PollStatus } from "@/components/poll-status"
import { ConnectionStateBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"

/**
 * What watches for money arriving: every connected bank, grouped under the
 * mailbox that forwards it. A bank still being set up links back to the exact
 * step it stopped at; a connected one to its details.
 */
export default async function BanksPage() {
	const t = await getTranslations("banks")

	const [sources, mailboxes, accounts] = await Promise.all([
		listNotificationSources(),
		listConnectedMailboxes().catch(() => []),
		listPayoutAccounts().catch(() => []),
	])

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
						<ButtonLink href="/banks/connect" size="lg">
							+ {t("connect")}
						</ButtonLink>
					</div>
				}
			/>

			<PageBody>
				{sources.length === 0 ? (
					<Section>
						<div className="flex flex-col items-center gap-3 px-4 py-10 text-center">
							<p className="max-w-[52ch] text-sm">
								{t("empty")}
							</p>
							<ButtonLink href="/banks/connect">
								+ {t("connect")}
							</ButtonLink>
						</div>
					</Section>
				) : (
					mailboxes.map((mailbox) => {
						const own = sources.filter(
							(source) =>
								source.connectedMailboxId ===
								mailbox.id,
						)
						if (own.length === 0) {
							return null
						}

						return (
							<Section
								key={mailbox.id}
								title={mailbox.address.toUpperCase()}
							>
								<ul>
									{own.map((source) => {
										const pending =
											source.state === "Pending"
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
														{
															source.displayName
														}
													</Link>
													<div className="truncate text-[11px] text-ink-600">
														{[
															source.senderPattern,
															source.payoutAccountId
																? accountName.get(
																		source.payoutAccountId,
																	)
																: null,
														]
															.filter(
																Boolean,
															)
															.join(
																" · ",
															)}
													</div>
												</div>
												<ConnectionStateBadge
													state={
														source.state
													}
													label={t(
														`state.${source.state}`,
													)}
												/>
												{pending ? (
													<ButtonLink
														href={`/banks/connect?source=${source.id}`}
														variant="honey"
														size="xs"
													>
														{t("finish")}{" "}
														→
													</ButtonLink>
												) : null}
											</li>
										)
									})}
								</ul>
							</Section>
						)
					})
				)}
			</PageBody>
		</>
	)
}
