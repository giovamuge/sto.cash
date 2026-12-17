import { notFound } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { AccountManager } from "@/app/(app)/payout-methods/[id]/account-manager"
import { BankFeed } from "@/app/(app)/payout-methods/[id]/bank-feed"
import { deleteAccountAndLeaveAction } from "@/app/(app)/payout-methods/[id]/actions"
import { Recognition } from "@/app/(app)/payout-methods/[id]/recognition"
import { TemplateSection } from "@/app/(app)/payout-methods/[id]/template-section"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import {
	listNotificationSources,
	listTemplates,
} from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { linkIndex } from "@/lib/mailboxes/links"

/** What the bank callback may report back on this page. */
const BANK_OUTCOMES = new Set([
	"connected",
	"declined",
	"rejected",
	"invalid_state",
	"not_configured",
])

/**
 * One account: its facts and settings, and whether payments into it are
 * noticed on their own, all in the design's single white section, with the
 * removal as a red link under it.
 */
export default async function AccountPage({
	params,
	searchParams,
}: {
	params: Promise<{ id: string }>
	searchParams: Promise<{ bank?: string }>
}) {
	const t = await getTranslations("account")
	const payout = await getTranslations("payoutMethods")
	const { id } = await params
	const { bank } = await searchParams

	const [accounts, sources, mailboxes] = await Promise.all([
		listPayoutAccounts(),
		listNotificationSources().catch(() => []),
		listConnectedMailboxes().catch(() => []),
	])
	const account = accounts.find((candidate) => candidate.id === id)
	if (!account) {
		notFound()
	}

	const links = linkIndex({ accounts, sources, mailboxes })
	const source = links.sourceOf(account)
	const mailbox = source ? links.mailboxOf(source) : undefined
	const sharedWith = source
		? links
				.accountsOf(source.id)
				.filter((other) => other.id !== account.id)
				.map((other) => other.displayName)
		: []
	const templates = source
		? await listTemplates(source.id).catch(() => [])
		: []

	return (
		<>
			<PageHeader
				back={{
					href: "/payout-methods",
					label: payout("title"),
				}}
				title={account.displayName}
				aside={
					<ButtonLink href="/link">
						{t("share")} ↗
					</ButtonLink>
				}
			/>

			<PageBody>
				<Section className="px-5 pb-3.5 pt-1.5">
					<AccountManager account={account} />
					<Recognition
						account={account}
						source={source}
						mailbox={mailbox}
						mailboxes={mailboxes}
						sharedWith={sharedWith}
					/>
					<BankFeed
						account={account}
						status={
							BANK_OUTCOMES.has(bank ?? "")
								? bank
								: undefined
						}
					/>
					{source ? (
						<TemplateSection
							sourceId={source.id}
							templates={templates}
						/>
					) : null}
				</Section>

				<div className="px-1">
					<ConfirmSubmit
						action={deleteAccountAndLeaveAction}
						fields={{ id: account.id }}
						label={payout("remove")}
						confirm={payout("removeConfirm")}
						keep={payout("keep")}
						triggerClassName="px-0 text-ember-600"
					/>
				</div>
			</PageBody>
		</>
	)
}
