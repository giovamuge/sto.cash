import Link from "next/link"
import { Suspense } from "react"
import { notFound } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { MailboxTools } from "@/app/(app)/inbox/[id]/mailbox-tools"
import {
	disconnectDirectAction,
	removeMailboxAction,
	removeSenderAction,
} from "@/app/(app)/inbox/actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { CopyButton } from "@/components/copy-button"
import { MailboxInbox } from "@/components/mailbox-inbox"
import { PollStatus } from "@/components/poll-status"
import {
	BankStatusBadge,
	ConnectionStateBadge,
} from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { FormError } from "@/components/ui/field"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { SectionSkeleton } from "@/components/ui/skeleton"
import { ApiError } from "@/lib/api/client"
import {
	getConnectedMailbox,
	getMailboxInbox,
} from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { bankStatus } from "@/lib/mailboxes/bank-status"

/**
 * One email: its address, the accounts whose bank writes here, its sto.cash
 * inbox, and the tools for its filter. Banks are never listed as such: what
 * the owner links to an email is an account.
 */
export default async function EmailPage({
	params,
	searchParams,
}: {
	params: Promise<{ id: string }>
	searchParams: Promise<{ failed?: string }>
}) {
	const t = await getTranslations("email")
	const common = await getTranslations("common")
	const [{ id }, { failed }] = await Promise.all([
		params,
		searchParams,
	])

	// None of these needs the mailbox record, only its id: they are in flight
	// while it is read. The inbox streams in behind the page; a failed read is
	// null, said as such in its section.
	const inbox = getMailboxInbox(id).catch(() => null)
	const sourcesRead = listNotificationSources().catch(() => [])
	const accountsRead = listPayoutAccounts().catch(() => [])

	const mailbox = await getConnectedMailbox(id).catch((error) => {
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})
	const [allSources, accounts] = await Promise.all([
		sourcesRead,
		accountsRead,
	])
	const sources = allSources.filter(
		(source) => source.connectedMailboxId === mailbox.id,
	)
	const linked = accounts.flatMap((account) => {
		const source = sources.find(
			(candidate) =>
				candidate.id === account.notificationSourceId,
		)
		return source ? [{ account, source }] : []
	})
	const unlinked = sources.filter(
		(source) =>
			!accounts.some(
				(account) =>
					account.notificationSourceId === source.id,
			),
	)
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
				<FormError
					messageKey={failed ? "common.genericError" : null}
				/>
				<div>
					<ButtonLink
						href="/inbox"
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
							href={`/inbox/connect?mailbox=${mailbox.id}`}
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
					title={t("accountsTitle").toUpperCase()}
					aside={
						<ButtonLink
							href="/payout-methods"
							variant="honey"
							size="xs"
						>
							+ {t("linkAccount")}
						</ButtonLink>
					}
				>
					{linked.length === 0 ? (
						<p className="p-4 text-xs text-ink-700">
							{t("noAccounts")}
						</p>
					) : (
						<ul>
							{linked.map(({ account, source }) => {
								const status = bankStatus(
									source,
									mailbox,
								)
								return (
									<li
										key={account.id}
										className="flex flex-wrap items-center gap-3 border-b border-paper-300 px-4 py-3 last:border-b-0"
									>
										<Link
											href={`/payout-methods/${account.id}`}
											className="min-w-0 flex-1 truncate text-sm font-bold no-underline"
										>
											{account.displayName}
										</Link>
										<BankStatusBadge
											status={status}
											label={t(
												`accountStatus.${status}`,
											)}
										/>
									</li>
								)
							})}
						</ul>
					)}
					{unlinked.length > 0 ? (
						<div className="flex flex-col gap-2 border-t-2 border-dashed border-paper-400 bg-paper-200 p-4">
							<p className="text-xs text-ink-700">
								{t("unlinkedHint")}
							</p>
							<ul className="flex flex-col gap-2">
								{unlinked.map((source) => (
									<li
										key={source.id}
										className="flex flex-wrap items-center gap-3"
									>
										<code className="min-w-0 flex-1 break-all font-mono text-xs">
											{source.senderPattern}
										</code>
										<ConfirmSubmit
											action={
												removeSenderAction
											}
											fields={{
												id: source.id,
												mailbox: mailbox.id,
											}}
											label={t("removeSender")}
											confirm={t(
												"removeSenderConfirm",
											)}
											keep={t("keep")}
										/>
									</li>
								))}
							</ul>
						</div>
					) : null}
				</Section>

				<MailboxInbox
					mailbox={mailbox}
					entries={inbox}
					sources={sources}
					accounts={accounts}
				/>

				{direct ? null : (
					<Suspense fallback={<SectionSkeleton />}>
						<MailboxTools
							mailbox={mailbox}
							sources={sources}
						/>
					</Suspense>
				)}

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
