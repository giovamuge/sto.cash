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
import {
	MailPart,
	MailPartSkeleton,
	MailSection,
	underlineLink,
} from "@/components/mail/parts"
import { MailboxInbox } from "@/components/mailbox-inbox"
import { FormError } from "@/components/ui/field"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { ApiError } from "@/lib/api/client"
import {
	getConnectedMailbox,
	getMailboxInbox,
} from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { linkIndex } from "@/lib/mailboxes/links"
import { AddressPart } from "@/app/(app)/inbox/[id]/address-part"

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

			<PageBody width="narrow">
				<FormError
					messageKey={failed ? "common.genericError" : null}
				/>
				<MailSection className="px-5">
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

					<AddressPart
						mailbox={mailbox}
						rule={unfinished}
					/>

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
						<Suspense fallback={<MailPartSkeleton />}>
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
