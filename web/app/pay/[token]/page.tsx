import { notFound } from "next/navigation"
import type { Metadata } from "next"
import { getFormatter, getTranslations } from "next-intl/server"

import { OpenTracker } from "@/app/pay/[token]/open-tracker"
import { PaymentMethods } from "@/app/pay/[token]/payment-methods"
import { PaymentWatch } from "@/app/pay/[token]/payment-watch"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { Tag } from "@/components/ui/pill"
import type { PublicPayment } from "@/lib/api/public"
import { getPublicPayment } from "@/lib/api/public"
import { PayerServiceUnavailable } from "@/app/pay/[token]/service-unavailable"
import { PublicCard } from "@/components/public-card"
import { Avatar } from "@/components/ui/avatar"
import { ButtonLink } from "@/components/ui/button"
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
	const waiting =
		payment.status === "Pending" ||
		payment.status === "NeedsReview"
	const returnHost = hostOf(payment.returnUrl)

	return (
		<PublicCard
			aside={
				<span className="text-meta font-semibold text-ink-600">
					{t("kicker")}
				</span>
			}
			footer={t("footer", { name: holder ?? t("thePayee") })}
		>
			{/* Who, how much, for what — read top to bottom in one glance. */}
			<div className="flex items-center gap-3">
				<Avatar name={holder} size="lg" />
				<div>
					{holder ? (
						<div className="text-title font-bold">
							{holder}
						</div>
					) : null}
					<div className="text-meta text-ink-600">
						{t("asksYouFor")}
					</div>
				</div>
			</div>

			<div className="flex flex-col gap-2">
				<span className="text-display-2xl font-bold leading-none tracking-amount tabular-nums">
					{formatMoney(
						format,
						payment.amount,
						payment.currency,
					)}
				</span>

				{payment.description ? (
					<span className="max-w-[36ch] text-lead font-bold">
						{payment.description}
					</span>
				) : null}

				<span className="flex flex-wrap items-center gap-x-3 gap-y-2 text-meta text-ink-600">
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
						<strong className="font-mono text-ink">
							{payment.token}
						</strong>
					</span>
				</span>
			</div>

			{settled ? (
				<p
					// A checkout announces the way back instead, below.
					role={returnHost ? undefined : "status"}
					className="section-shell p-5 text-center text-lead font-bold"
				>
					{t("alreadyPaid")}
				</p>
			) : (
				<>
					<PaymentMethods payment={payment} />
					<p className="text-meta text-ink-600">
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

			{payment.returnUrl && returnHost ? (
				<div className="flex flex-col items-start gap-2">
					{settled ? (
						<p
							role="status"
							className="text-meta font-bold"
						>
							{t("returning", { host: returnHost })}
						</p>
					) : null}
					<ButtonLink
						href={payment.returnUrl}
						rel="noopener noreferrer"
						variant={settled ? "cta" : "ghost"}
					>
						{t(settled ? "backToSite" : "leaveToSite", {
							host: returnHost,
						})}
					</ButtonLink>
				</div>
			) : null}

			<PaymentWatch
				waiting={waiting}
				successUrl={
					settled && returnHost ? payment.returnUrl : null
				}
			/>
			<OpenTracker token={payment.token} />
		</PublicCard>
	)
}

/** The site's name as the payer knows it, or null for a URL that is not one. */
function hostOf(url: string | null): string | null {
	try {
		return url ? new URL(url).host : null
	} catch {
		return null
	}
}
