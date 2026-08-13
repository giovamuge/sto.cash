import { notFound } from "next/navigation"
import type { Metadata } from "next"
import { getFormatter, getTranslations } from "next-intl/server"

import { CopyButton } from "@/components/copy-button"
import { OpenTracker } from "@/app/pay/[token]/open-tracker"
import { PaymentMethods } from "@/app/pay/[token]/payment-methods"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { Card } from "@/components/ui/card"
import type { PublicPayment } from "@/lib/api/public"
import { getPublicPayment } from "@/lib/api/public"

/**
 * What the payer sees. No account, no session — they hold a token and nothing
 * else, which is exactly what the API's public endpoint expects.
 *
 * The page is not indexed: a payment link is not content, and a search engine
 * following one would put amounts into results.
 */
export const metadata: Metadata = {
	robots: { index: false, follow: false },
}

export default async function PayPage({
	params,
}: {
	params: Promise<{ token: string }>
}) {
	const t = await getTranslations("pay")
	const payments = await getTranslations("payments")
	const common = await getTranslations("common")
	const format = await getFormatter()
	const { token } = await params

	const payment: PublicPayment | null =
		await getPublicPayment(token)

	if (!payment) {
		notFound()
	}

	const settled = payment.status === "Paid"

	return (
		<main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center gap-6 px-4 py-10">
			<header className="text-center">
				<h1 className="text-2xl font-extrabold">sto.cash</h1>
			</header>

			<Card className="space-y-6 text-center">
				<div>
					<p className="text-sm font-semibold text-neutral-700">
						{t("amountDue")}
					</p>
					<p className="text-4xl font-extrabold tabular-nums">
						{format.number(payment.amount, {
							style: "currency",
							currency: payment.currency,
						})}
					</p>
				</div>

				<PaymentStatusBadge
					status={payment.status}
					label={payments(`statusLabel.${payment.status}`)}
				/>

				{settled ? (
					<p className="text-sm">{t("alreadyPaid")}</p>
				) : (
					<div className="space-y-3 border-t-2 border-black pt-5">
						<p className="text-sm font-semibold">
							{t("reference")}
						</p>
						<code className="font-token block break-all border-2 border-black bg-golden-bell-100 px-3 py-2 text-xl font-bold">
							{payment.token}
						</code>
						<div className="flex justify-center">
							<CopyButton
								value={payment.token}
								label={common("copy")}
								copiedLabel={common("copied")}
							/>
						</div>
						<p className="text-sm text-neutral-700">
							{t("instructions")}
						</p>
						<PaymentMethods payment={payment} />
						<p className="text-xs text-neutral-600">
							{t("expires", {
								date: format.dateTime(
									new Date(payment.expiresAt),
									{ dateStyle: "long" },
								),
							})}
						</p>
					</div>
				)}
			</Card>

			<p className="text-center text-xs text-neutral-600">
				{t("noAccountNeeded")}
			</p>

			<OpenTracker token={payment.token} />
		</main>
	)
}
