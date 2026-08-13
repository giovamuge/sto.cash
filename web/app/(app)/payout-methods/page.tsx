import { getTranslations } from "next-intl/server"

import { AddMethod } from "@/app/(app)/payout-methods/add-method"
import { MethodCard } from "@/app/(app)/payout-methods/method-card"
import { Card, CardTitle } from "@/components/ui/card"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"

/**
 * Where the money arrives. Previously "Banche", which described only one of
 * the three methods and framed the page around picking an institution from a
 * list — the thing that turned out to be the worst part of it.
 */
export default async function PayoutMethodsPage() {
	const t = await getTranslations("payoutMethods")

	const [accounts, sources] = await Promise.all([
		listPayoutAccounts(),
		listNotificationSources(),
	])

	return (
		<div className="enter-nbrtlsm mx-auto max-w-2xl space-y-6">
			<div className="space-y-1">
				<h1 className="text-2xl font-extrabold">
					{t("title")}
				</h1>
				<p className="text-sm text-neutral-700">
					{t("subtitle")}
				</p>
			</div>

			{accounts.length > 0 ? (
				<div className="stagger-nbrtlsm space-y-3">
					{accounts.map((account) => (
						<MethodCard
							key={account.id}
							account={account}
							sources={sources}
						/>
					))}
				</div>
			) : null}

			<Card className="space-y-4">
				<CardTitle>{t("add.title")}</CardTitle>
				{accounts.length === 0 ? (
					<p className="text-sm text-neutral-700">
						{t("empty")}
					</p>
				) : null}
				<AddMethod />
			</Card>
		</div>
	)
}
