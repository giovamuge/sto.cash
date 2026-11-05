import { connectUrl } from "@/lib/mailboxes/connect-url"
import Link from "next/link"
import { Suspense } from "react"
import { notFound } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { MailboxTools } from "@/app/(app)/inbox/[id]/mailbox-tools"
import { AccountsSection } from "@/app/(app)/inbox/[id]/accounts-section"
import {
	disconnectDirectAction,
	removeMailboxAction,
} from "@/app/(app)/inbox/actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { AddressCard } from "@/components/ui/address-card"
import { MailboxInbox } from "@/components/mailbox-inbox"
import { PollStatus } from "@/components/poll-status"
import { ConnectionStateBadge } from "@/components/ui/badge"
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
import { linkIndex } from "@/lib/mailboxes/links"

/**
 * One mailbox: its address, the accounts whose bank writes here, its sto.cash
 * inbox, and the tools for its filter. Banks are never listed as such: what
 * the owner links to a mailbox is an account.
 */
export default async function MailboxPage({
	params,
	searchParams,
}: {
	params: Promise<{ id: string }>
	searchParams: Promise<{ failed?: string }>
}) {
	const t = await getTranslations("email")
	const common = await getTranslations("common")
	const tInbox = await getTranslations("inbox")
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
	const { sources, linked, unlinked } = linkIndex({
		accounts,
		sources: allSources,
	}).on(mailbox.id)
	const direct = mailbox.method === "Direct"
	const unfinished = !direct && mailbox.state === "Pending"

	return (
		<>
			<PageHeader
				title={mailbox.address}
				subtitle={t("detailSubtitle")}
				back={{ href: "/inbox", label: t("back") }}
				aside={<PollStatus />}
			/>

			<PageBody>
				<FormError
					messageKey={failed ? "common.genericError" : null}
				/>
				{unfinished ? (
					<div className="flex flex-wrap items-center gap-3 rounded-tile border-2 border-ink bg-honey p-4">
						<p className="min-w-0 flex-1 text-body font-bold">
							{t("unfinished")}
						</p>
						<ButtonLink
							href={connectUrl({ mailbox: mailbox.id })}
						>
							{t("resume")} →
						</ButtonLink>
					</div>
				) : null}

				<Section
					title={t("addressTitle")}
					aside={
						<ConnectionStateBadge
							state={mailbox.state}
							label={t(`state.${mailbox.state}`)}
						/>
					}
				>
					{mailbox.ingestAddress ? (
						<div className="flex flex-col gap-4 p-4">
							<AddressCard
								value={mailbox.ingestAddress}
								copy={common("copy")}
								copied={common("copied")}
								accessibleLabel={common("copyNamed", {
									name: mailbox.ingestAddress,
								})}
							/>
							<p className="max-w-prose text-meta text-ink-700">
								{tInbox("forwardNote")}
							</p>
							<div className="grid gap-4 border-t-1.5 border-paper-300 pt-4 text-meta sm:grid-cols-2">
								<div>
									<p className="font-bold">
										{tInbox("forwardStep1Title")}
									</p>
									<p className="text-ink-600">
										{tInbox("forwardStep1")}
									</p>
								</div>
								<div>
									<p className="font-bold">
										{tInbox("forwardStep2Title")}
									</p>
									<p className="text-ink-600">
										{tInbox("forwardStep2")}{" "}
										<Link
											href="/payout-methods"
											className="font-bold text-ink"
										>
											{tInbox("toAccounts")}
										</Link>
									</p>
								</div>
							</div>
						</div>
					) : (
						<p className="p-4 text-meta text-ink-700">
							{t("direct")}
						</p>
					)}
				</Section>

				<AccountsSection
					mailbox={mailbox}
					linked={linked}
					unlinked={unlinked}
				/>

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

				<Section title={t("removeTitle")}>
					<div className="flex flex-wrap items-center gap-3 p-4">
						<p className="min-w-0 flex-1 text-meta text-ink-700">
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
