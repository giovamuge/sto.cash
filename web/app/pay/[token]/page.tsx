import { notFound } from "next/navigation"
import type { Metadata } from "next"
import { getFormatter, getTranslations } from "next-intl/server"

import { OpenTracker } from "@/app/pay/[token]/open-tracker"
import { PaymentMethods } from "@/app/pay/[token]/payment-methods"
import { PaymentStatusBadge } from "@/components/ui/badge"
import type { PublicPayment } from "@/lib/api/public"
import { getPublicPayment } from "@/lib/api/public"
import { PayerServiceUnavailable } from "@/app/pay/[token]/service-unavailable"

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
		<main className="flex min-h-dvh items-center justify-center px-4 py-8">
			<div className="anim-enter w-full max-w-[520px] overflow-hidden rounded-card border-3 border-ink bg-paper-50">
				<header className="flex items-center justify-between gap-3 border-b-3 border-ink bg-paper-200 px-6 py-5">
					<span className="text-lg font-bold">
						sto<span className="text-ember">.cash</span>
					</span>
					<span className="text-[10px] uppercase tracking-[0.08em] text-ink-600">
						{t("kicker")}
					</span>
				</header>

				<div className="flex flex-col items-center gap-2.5 px-6 pb-2 pt-6 text-center">
					<span className="flex h-[72px] w-[72px] items-center justify-center rounded-full border-3 border-ink bg-ember text-2xl font-bold text-white">
						{initial}
					</span>

					{holder ? (
						<span className="text-[13px] font-bold">
							{holder}
						</span>
					) : null}

					<span className="text-[11px] uppercase tracking-[0.08em] text-ink-600">
						{t("asksYouFor")}
					</span>

					<span className="font-mono text-[40px] font-extrabold leading-none tabular-nums">
						{format.number(payment.amount, {
							style: "currency",
							currency: payment.currency,
						})}
					</span>

					{payment.dueDate && !settled ? (
						<span className="rounded-full border-2 border-ink bg-honey px-3 py-0.5 text-[11px] font-bold">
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

					{payment.description ? (
						<span className="max-w-[36ch] text-[15px] font-bold">
							{payment.description}
						</span>
					) : null}

					<span className="text-[11px] text-ink-600">
						{t("ref")}{" "}
						<strong className="font-mono">
							{payment.token}
						</strong>
					</span>

					<PaymentStatusBadge
						status={payment.status}
						label={payments(
							`statusLabel.${payment.status}`,
						)}
					/>
				</div>

				{settled ? (
					<p className="px-6 pb-7 pt-3 text-center text-[13px]">
						{t("alreadyPaid")}
					</p>
				) : (
					<>
						<PaymentMethods payment={payment} />
						<p className="px-6 pb-2 text-center text-[11px] text-ink-600">
							{t("expires", {
								date: format.dateTime(
									new Date(payment.expiresAt),
									{ dateStyle: "long" },
								),
							})}
						</p>
					</>
				)}

				<p className="border-t-2 border-dashed border-paper-400 px-6 py-3 text-center text-[10px] text-paper-600">
					{t("indirectNotice")}
				</p>
			</div>

			<OpenTracker token={payment.token} />
		</main>
	)
}
