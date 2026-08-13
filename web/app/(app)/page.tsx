import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { Button } from "@/components/ui/button"
import { Card, CardTitle, Stat } from "@/components/ui/card"
import { listPayments } from "@/lib/api/payments"

export default async function DashboardPage() {
	const t = await getTranslations("dashboard")

	// One call, counted here: the API has no aggregate endpoint and inventing
	// three status-filtered requests to avoid a little arithmetic would be
	// slower, not faster.
	const payments = await listPayments()

	const count = (status: string) =>
		payments.filter((payment) => payment.status === status).length

	return (
		<div className="space-y-8">
			<div className="flex flex-wrap items-center justify-between gap-3">
				<h1 className="text-2xl font-extrabold">
					{t("title")}
				</h1>
				<div className="flex gap-2">
					<Link href="/payout-methods">
						<Button variant="outline">
							{t("addBank")}
						</Button>
					</Link>
					<Link href="/payments/new">
						<Button>{t("newPayment")}</Button>
					</Link>
				</div>
			</div>

			<div className="grid gap-4 sm:grid-cols-3">
				<Stat
					label={t("pendingPayments")}
					value={count("Pending")}
					href="/payments?status=Pending"
				/>
				<Stat
					label={t("paidPayments")}
					value={count("Paid")}
					href="/payments?status=Paid"
				/>
				<Stat
					label={t("needsReview")}
					value={count("NeedsReview")}
					href="/payments?status=NeedsReview"
				/>
			</div>

			{payments.length === 0 ? (
				<Card className="space-y-3">
					<CardTitle>{t("connectedBanks")}</CardTitle>
					<p className="text-sm text-neutral-700">
						{t("noBanks")}
					</p>
					<Link href="/payout-methods">
						<Button variant="outline">
							{t("addBank")}
						</Button>
					</Link>
				</Card>
			) : null}
		</div>
	)
}
