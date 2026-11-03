import { getTranslations } from "next-intl/server"

import { AccountCard } from "@/app/(app)/payout-methods/account-card"
import { QuickAdd } from "@/app/(app)/payout-methods/quick-add"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { me } from "@/lib/api/auth"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { accountStatus } from "@/lib/mailboxes/bank-status"

/**
 * Where the money arrives. Adding comes first because an owner with no account
 * cannot ask anyone for anything; the list follows, each account stating
 * whether payments into it are noticed automatically.
 */
export default async function PayoutMethodsPage() {
	const t = await getTranslations("payoutMethods")

	const [accounts, sources, mailboxes, user] = await Promise.all([
		listPayoutAccounts(),
		listNotificationSources().catch(() => []),
		listConnectedMailboxes().catch(() => []),
		me(),
	])

	return (
		<>
			<PageHeader title={t("title")} subtitle={t("subtitle")} />

			<PageBody>
				<Section
					title={t("add.title").toUpperCase()}
					tone="action"
				>
					<QuickAdd
						defaultHolder={user.displayName ?? undefined}
					/>
				</Section>

				<Section
					title={t("yourAccounts").toUpperCase()}
					aside={
						<span className="font-mono text-xs">
							{accounts.length}
						</span>
					}
				>
					{accounts.length === 0 ? (
						<p className="px-4 py-10 text-center text-xs text-ink-600">
							{t("empty")}
						</p>
					) : (
						accounts.map((account) => (
							<AccountCard
								key={account.id}
								account={account}
								detection={accountStatus(
									account,
									sources,
									mailboxes,
								)}
							/>
						))
					)}
				</Section>
			</PageBody>
		</>
	)
}
