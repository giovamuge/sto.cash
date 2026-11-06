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
import { CopyButton } from "@/components/copy-button"
import {
	MailPart,
	MailPartTitle,
	MailSection,
	underlineLink,
} from "@/components/mail/parts"
import { MailboxInbox } from "@/components/mailbox-inbox"
import { ConnectionStateBadge } from "@/components/ui/badge"
import { FormError } from "@/components/ui/field"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Bone } from "@/components/ui/skeleton"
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
				back={{ href: "/inbox", label: t("backShort") }}
			/>

			<PageBody>
				<FormError
					messageKey={failed ? "common.genericError" : null}
				/>
				<MailSection className="max-w-[760px] px-5">
					{unfinished ? (
						<MailPart
							rule={false}
							className="flex flex-wrap items-center gap-x-4 gap-y-2"
						>
							<p className="min-w-0 flex-1 basis-56 text-body font-bold">
								{t("unfinished")}
							</p>
							<Link
								href={connectUrl({
									mailbox: mailbox.id,
								})}
								className={underlineLink}
							>
								{t("resume")} ›
							</Link>
						</MailPart>
					) : null}

					<MailPart rule={unfinished}>
						<MailPartTitle
							aside={
								<ConnectionStateBadge
									state={mailbox.state}
									label={t(
										`state.${mailbox.state}`,
									)}
								/>
							}
						>
							{t("addressTitle")}
						</MailPartTitle>
						{mailbox.ingestAddress ? (
							<div className="flex flex-col gap-3">
								<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
									<code className="min-w-0 flex-1 basis-60 break-all font-mono text-display-xs font-bold tracking-title">
										{mailbox.ingestAddress}
									</code>
									<CopyButton
										value={mailbox.ingestAddress}
										label={tInbox("copyAddress")}
										copiedLabel={common("copied")}
										accessibleLabel={common(
											"copyNamed",
											{
												name: mailbox.ingestAddress,
											},
										)}
										variant="honey"
									/>
								</div>
								<p className="max-w-[64ch] text-meta text-ink-700">
									{tInbox("forwardNote")}
								</p>
								<div className="grid gap-x-7 gap-y-3.5 border-t-1.5 border-paper-300 pt-3.5 text-meta sm:grid-cols-2">
									<div>
										<p className="font-bold">
											{tInbox(
												"forwardStep1Title",
											)}
										</p>
										<p className="text-ink-600">
											{tInbox("forwardStep1")}
										</p>
									</div>
									<div>
										<p className="font-bold">
											{tInbox(
												"forwardStep2Title",
											)}
										</p>
										<p className="text-ink-600">
											{tInbox("forwardStep2")}{" "}
											<Link
												href="/payout-methods"
												className={
													underlineLink
												}
											>
												{tInbox("toAccounts")}
											</Link>
										</p>
									</div>
								</div>
							</div>
						) : (
							<p className="text-meta text-ink-700">
								{t("direct")}
							</p>
						)}
					</MailPart>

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
						<Suspense
							fallback={
								<MailPart>
									<Bone className="h-16 w-full" />
								</MailPart>
							}
						>
							<MailboxTools
								mailbox={mailbox}
								sources={sources}
							/>
						</Suspense>
					)}

					<MailPart className="flex flex-wrap items-center gap-3">
						<p className="min-w-0 flex-1 basis-56 text-meta text-ink-700">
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
					</MailPart>
				</MailSection>
			</PageBody>
		</>
	)
}
