import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { PollStatus } from "@/components/poll-status"
import { ConnectionStateBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"

/**
 * The emails whose notifications reach sto.cash. Each has its own address and
 * its own sto.cash inbox; one still being set up resumes at the step it
 * stopped at, worked out from the server's records.
 */
export default async function EmailsPage() {
	const t = await getTranslations("email")
	const [mailboxes, sources] = await Promise.all([
		listConnectedMailboxes().catch(() => []),
		listNotificationSources().catch(() => []),
	])

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={
					<div className="flex flex-wrap items-center gap-3">
						<PollStatus />
						<ButtonLink href="/email/connect" size="lg">
							+ {t("connect")}
						</ButtonLink>
					</div>
				}
			/>

			<PageBody>
				<Section title={t("listTitle").toUpperCase()}>
					{mailboxes.length === 0 ? (
						<div className="flex flex-col items-center gap-3 px-4 py-10 text-center">
							<p className="max-w-[52ch] text-sm">
								{t("empty")}
							</p>
							<ButtonLink href="/email/connect">
								+ {t("connect")}
							</ButtonLink>
						</div>
					) : (
						<ul>
							{mailboxes.map((mailbox) => {
								const banks = sources.filter(
									(source) =>
										source.connectedMailboxId ===
										mailbox.id,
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
												href={`/email/${mailbox.id}`}
												className="block truncate text-sm font-bold no-underline"
											>
												{mailbox.address}
											</Link>
											<div className="truncate text-xs text-ink-600">
												{t("banks", {
													count: banks,
												})}
												{mailbox.method ===
												"Direct"
													? ` · ${t("direct")}`
													: null}
											</div>
										</div>
										<ConnectionStateBadge
											state={mailbox.state}
											label={t(
												`state.${mailbox.state}`,
											)}
										/>
										{unfinished ? (
											<ButtonLink
												href={`/email/connect?mailbox=${mailbox.id}`}
												variant="honey"
												size="xs"
												aria-label={t(
													"resumeFor",
													{
														address:
															mailbox.address,
													},
												)}
											>
												{t("resume")} →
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
