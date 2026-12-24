import { getTranslations } from "next-intl/server"

import { EmptyState } from "@/components/ui/section-parts"
import { AccountCard } from "@/app/(app)/payout-methods/account-card"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { bankOutcome } from "@/lib/banks/connect-outcome"
import { linkIndex } from "@/lib/mailboxes/links"

/**
 * Where the money arrives: one coloured card per account, each stating whether
 * payments into it are noticed automatically. Adding one has its own page.
 */
export default async function AccountsPage({
	searchParams,
}: {
	searchParams: Promise<{ bank?: string }>
}) {
	const t = await getTranslations("payoutMethods")
	const bankFeed = await getTranslations("account.bankFeed")
	// A consent that no longer says which account it was for ends up here.
	const outcome = bankOutcome((await searchParams).bank)

	const [accounts, sources, mailboxes] = await Promise.all([
		listPayoutAccounts(),
		listNotificationSources().catch(() => []),
		listConnectedMailboxes().catch(() => []),
	])

	const links = linkIndex({ accounts, sources, mailboxes })
	const add = (
		<ButtonLink href="/payout-methods/new">
			+ {t("addAccount")}
		</ButtonLink>
	)

	return (
		<>
			<PageHeader
				eyebrow={t("eyebrow")}
				title={t("title")}
				aside={accounts.length > 0 ? add : null}
			/>

			<PageBody>
				{outcome ? (
					<p role="status" className="text-meta font-bold">
						{bankFeed(`outcome.${outcome}`)}
					</p>
				) : null}
				{accounts.length === 0 ? (
					<Section>
						<EmptyState action={add}>
							{t("empty")}
						</EmptyState>
					</Section>
				) : (
					<ul className="grid grid-cols-[repeat(auto-fill,minmax(240px,1fr))] gap-4.5">
						{accounts.map((account) => (
							<li key={account.id} className="flex">
								<AccountCard
									account={account}
									detection={links.statusOf(
										account,
									)}
								/>
							</li>
						))}
					</ul>
				)}
			</PageBody>
		</>
	)
}
