import { notFound } from "next/navigation"
import type { Metadata } from "next"
import { getFormatter, getTranslations } from "next-intl/server"

import { OpenTracker } from "@/app/pay/[token]/open-tracker"
import { PaymentMethods } from "@/app/pay/[token]/payment-methods"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { Tag } from "@/components/ui/pill"
import type { PublicPayment } from "@/lib/api/public"
import { getPublicPayment } from "@/lib/api/public"
import { PayerServiceUnavailable } from "@/app/pay/[token]/service-unavailable"
import { PublicCard } from "@/components/public-card"
import { Avatar } from "@/components/ui/avatar"
import { formatMoment, formatMoney } from "@/lib/format"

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

	return (
		<PublicCard
			aside={
				<span className="text-2xs uppercase tracking-label text-ink-600">
					{t("kicker")}
				</span>
			}
			footer={t("indirectNotice")}
		>
			{/* Who, how much, for what — read top to bottom in one glance. */}
			<div className="flex flex-col items-center gap-3 px-5 pb-2 pt-7 text-center">
				<span className="flex items-center gap-2.5 text-lead">
					<Avatar name={holder} size="md" />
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

				<span className="font-mono text-display-xl font-extrabold leading-none tabular-nums">
					{formatMoney(
						format,
						payment.amount,
						payment.currency,
					)}
				</span>

				{payment.description ? (
					<span className="max-w-[36ch] text-callout font-bold">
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
						<Tag className="px-3">
							{t("dueBy", {
								date: formatMoment(
									format,
									payment.dueDate,
									"long",
								),
							})}
						</Tag>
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
				<p className="px-5 pb-8 pt-4 text-center text-lead">
					{t("alreadyPaid")}
				</p>
			) : (
				<>
					<PaymentMethods payment={payment} />
					<p className="px-5 pb-4 text-center text-xs text-ink-600">
						{t("expires", {
							date: formatMoment(
								format,
								payment.expiresAt,
								"long",
							),
						})}
					</p>
				</>
			)}

			<OpenTracker token={payment.token} />
		</PublicCard>
	)
}
