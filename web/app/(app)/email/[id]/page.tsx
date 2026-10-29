import Link from "next/link"
import { notFound } from "next/navigation"
import { getTranslations } from "next-intl/server"

import {
	disconnectDirectAction,
	removeMailboxAction,
} from "@/app/(app)/email/actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { CopyButton } from "@/components/copy-button"
import { MailboxInbox } from "@/components/mailbox-inbox"
import { PollStatus } from "@/components/poll-status"
import {
	BankStatusBadge,
	ConnectionStateBadge,
} from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { ApiError } from "@/lib/api/client"
import { getConnectedMailbox } from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { bankStatus } from "@/lib/mailboxes/bank-status"

/**
 * One email: its sto.cash inbox — everything that reached its address and
 * what became of it — and the banks linked to it. Banks are not inside the
 * email: each has its own page, and this only says which ones write here.
 */
export default async function EmailPage({
	params,
}: {
	params: Promise<{ id: string }>
}) {
	const t = await getTranslations("email")
	const common = await getTranslations("common")
	const { id } = await params

	const mailbox = await getConnectedMailbox(id).catch((error) => {
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})
	const banks = (
		await listNotificationSources().catch(() => [])
	).filter((source) => source.connectedMailboxId === mailbox.id)
	const direct = mailbox.method === "Direct"
	const unfinished = !direct && mailbox.state === "Pending"

	return (
		<>
			<PageHeader
				title={mailbox.address}
				subtitle={t("detailSubtitle")}
				aside={<PollStatus />}
			/>

			<PageBody>
				<div>
					<ButtonLink
						href="/email"
						variant="outline"
						size="sm"
					>
						← {t("back")}
					</ButtonLink>
				</div>

				{unfinished ? (
					<div className="flex flex-wrap items-center gap-3 rounded-tile border-3 border-ink bg-honey p-4">
						<p className="min-w-0 flex-1 text-sm font-bold">
							{t("unfinished")}
						</p>
						<ButtonLink
							href={`/email/connect?mailbox=${mailbox.id}`}
						>
							{t("resume")} →
						</ButtonLink>
					</div>
				) : null}

				<Section
					title={t("addressTitle").toUpperCase()}
					aside={
						<ConnectionStateBadge
							state={mailbox.state}
							label={t(`state.${mailbox.state}`)}
						/>
					}
				>
					{mailbox.ingestAddress ? (
						<div className="flex flex-wrap items-center gap-2 p-4">
							<code className="min-w-0 flex-1 break-all font-mono text-sm font-bold">
								{mailbox.ingestAddress}
							</code>
							<CopyButton
								value={mailbox.ingestAddress}
								label={common("copy")}
								copiedLabel={common("copied")}
								size="xs"
							/>
						</div>
					) : (
						<p className="p-4 text-xs text-ink-700">
							{t("direct")}
						</p>
					)}
				</Section>

				<Section
					title={t("banksTitle").toUpperCase()}
					aside={
						unfinished ? null : (
							<ButtonLink
								href={`/banks/add?mailbox=${mailbox.id}`}
								variant="honey"
								size="xs"
							>
								+ {t("addBank")}
							</ButtonLink>
						)
					}
				>
					{banks.length === 0 ? (
						<p className="p-4 text-xs text-ink-700">
							{t("noBanks")}
						</p>
					) : (
						<ul>
							{banks.map((bank) => {
								const status = bankStatus(
									bank,
									mailbox,
								)
								return (
									<li
										key={bank.id}
										className="flex flex-wrap items-center gap-3 border-b border-paper-300 px-4 py-3 last:border-b-0"
									>
										<Link
											href={`/banks/${bank.id}`}
											className="min-w-0 flex-1 truncate text-sm font-bold no-underline"
										>
											{bank.displayName}
										</Link>
										<BankStatusBadge
											status={status}
											label={t(
												`bankStatus.${status}`,
											)}
										/>
									</li>
								)
							})}
						</ul>
					)}
				</Section>

				<MailboxInbox mailbox={mailbox} sources={banks} />

				<Section title={t("removeTitle").toUpperCase()}>
					<div className="flex flex-wrap items-center gap-3 p-4">
						<p className="min-w-0 flex-1 text-xs text-ink-700">
							{direct
								? t("disconnectHint")
								: t("removeHint")}
						</p>
						<ConfirmSubmit
							action={
								direct
									? disconnectDirectAction
									: removeMailboxAction
							}
							fields={{ id: mailbox.id }}
							label={
								direct ? t("disconnect") : t("remove")
							}
							confirm={
								direct
									? t("disconnectConfirm")
									: t("removeConfirm")
							}
							keep={t("keep")}
						/>
					</div>
				</Section>
			</PageBody>
		</>
	)
}
