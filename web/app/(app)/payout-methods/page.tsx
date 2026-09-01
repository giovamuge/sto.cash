import { getTranslations } from "next-intl/server"

import { AccountRow } from "@/app/(app)/payout-methods/account-row"
import { AddMethod } from "@/app/(app)/payout-methods/add-method"
import { PollStatus } from "@/components/poll-status"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"

/**
 * Where the money arrives, and what watches for it.
 */
export default async function PayoutMethodsPage() {
	const t = await getTranslations("payoutMethods")

	const [accounts, sources] = await Promise.all([
		listPayoutAccounts(),
		listNotificationSources(),
	])

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={<PollStatus />}
			/>

			<PageBody>
				<Section
					title={`+ ${t("add.title").toUpperCase()}`}
					tone="action"
				>
					<AddMethod />
				</Section>

				<Section title={t("yourAccounts").toUpperCase()}>
					{accounts.length === 0 ? (
						<p className="px-4 py-10 text-center text-xs text-ink-600">
							{t("empty")}
						</p>
					) : (
						accounts.map((account) => (
							<AccountRow
								key={account.id}
								account={account}
								sources={sources.filter(
									(source) =>
										source.payoutAccountId ===
										account.id,
								)}
							/>
						))
					)}
				</Section>
			</PageBody>
		</>
	)
}
