import { notFound } from "next/navigation"
import type { Metadata } from "next"
import { getFormatter, getTranslations } from "next-intl/server"

import { OpenTracker } from "@/app/pay/[token]/open-tracker"
import { PaymentMethods } from "@/app/pay/[token]/payment-methods"
import { PaymentStatusBadge } from "@/components/ui/badge"
import type { PublicPayment } from "@/lib/api/public"
import { getPublicPayment } from "@/lib/api/public"
import { PayerServiceUnavailable } from "@/app/pay/[token]/service-unavailable"
import { PublicCard } from "@/components/public-card"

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
	const format = await getFormatter()
	const { token } = await params

	const result = await getPublicPayment(token)

	// "We cannot reach the service" is not "this payment does not exist". A
	// payer holding a valid link during an outage must not be told their
	// payment is gone — they would stop trying.
	if (result.kind === "unavailable") {
		return <PayerServiceUnavailable />
	}

	if (result.kind === "notFound") {
		notFound()
	}

	const payment: PublicPayment = result.payment

	const settled = payment.status === "Paid"
	const holder = payment.payee?.holderName
	const initial = (holder?.trim().charAt(0) || "?").toUpperCase()

	return (
		<PublicCard
			aside={
				<span className="text-[11px] uppercase tracking-[0.08em] text-ink-600">
					{t("kicker")}
				</span>
			}
			footer={t("indirectNotice")}
		>
			{/* Who, how much, for what — read top to bottom in one glance. */}
			<div className="flex flex-col items-center gap-3 px-5 pb-2 pt-7 text-center">
				<span className="flex items-center gap-2.5 text-[15px]">
					<span className="flex h-9 w-9 items-center justify-center rounded-full border-2 border-ink bg-ember text-sm font-bold text-white">
						{initial}
					</span>
					<span>
						{holder ? (
							<strong className="font-bold">
								{holder}
							</strong>
						) : null}{" "}
						<span className="text-ink-700">
							{t("asksYouFor")}
						</span>
					</span>
				</span>

				<span className="font-mono text-[44px] font-extrabold leading-none tabular-nums">
					{format.number(payment.amount, {
						style: "currency",
						currency: payment.currency,
					})}
				</span>

				{payment.description ? (
					<span className="max-w-[36ch] text-[17px] font-bold">
						{payment.description}
					</span>
				) : null}

				<span className="flex flex-wrap items-center justify-center gap-x-3 gap-y-2 text-xs text-ink-600">
					<PaymentStatusBadge
						status={payment.status}
						label={payments(
							`statusLabel.${payment.status}`,
						)}
					/>
					{payment.dueDate && !settled ? (
						<span className="rounded-full border-2 border-ink bg-honey px-3 py-0.5 text-[11px] font-bold text-ink">
							{t("dueBy", {
								date: format.dateTime(
									new Date(payment.dueDate),
									{
										dateStyle: "long",
									},
								),
							})}
						</span>
					) : null}
					<span>
						{t("ref")}{" "}
						<strong className="font-mono">
							{payment.token}
						</strong>
					</span>
				</span>
			</div>

			{settled ? (
				<p className="px-5 pb-8 pt-4 text-center text-[15px]">
					{t("alreadyPaid")}
				</p>
			) : (
				<>
					<PaymentMethods payment={payment} />
					<p className="px-5 pb-4 text-center text-xs text-ink-600">
						{t("expires", {
							date: format.dateTime(
								new Date(payment.expiresAt),
								{
									dateStyle: "long",
								},
							),
						})}
					</p>
				</>
			)}

			<OpenTracker token={payment.token} />
		</PublicCard>
	)
}
