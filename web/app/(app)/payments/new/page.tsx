import { getTranslations } from "next-intl/server"

import { Card } from "@/components/ui/card"
import { PaymentForm } from "@/app/(app)/payments/new/payment-form"
import { listPayoutAccounts } from "@/lib/api/payouts"

export default async function NewPaymentPage() {
	const t = await getTranslations("payments")

	const accounts = await listPayoutAccounts()

	return (
		<div className="enter-nbrtlsm mx-auto max-w-xl space-y-6">
			<h1 className="text-2xl font-extrabold">{t("new")}</h1>
			<Card>
				<PaymentForm accounts={accounts} />
			</Card>
		</div>
	)
}
