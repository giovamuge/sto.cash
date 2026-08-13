import Link from "next/link"
import { notFound } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"

import {
	confirmPaidAction,
	dismissReviewAction,
} from "@/app/(app)/payments/actions"
import { PaymentActivity } from "@/app/(app)/payments/[id]/activity"
import { CopyButton } from "@/components/copy-button"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card, CardTitle } from "@/components/ui/card"
import { ApiError } from "@/lib/api/client"
import { getPayment } from "@/lib/api/payments"

export default async function PaymentPage({
	params,
}: {
	params: Promise<{ id: string }>
}) {
	const t = await getTranslations("payments")
	const common = await getTranslations("common")
	const format = await getFormatter()
	const { id } = await params

	const payment = await getPayment(id).catch((error) => {
		// A payment belonging to someone else answers 404 as well — the API
		// scopes every lookup by owner, so there is nothing extra to check.
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})

	return (
		<div className="mx-auto max-w-2xl space-y-6">
			<Link href="/payments" className="text-sm underline">
				← {t("title")}
			</Link>

			<Card className="space-y-5">
				<div className="flex flex-wrap items-start justify-between gap-3">
					<div>
						<div className="text-3xl font-extrabold tabular-nums">
							{format.number(payment.amount, {
								style: "currency",
								currency: payment.currency,
							})}
						</div>
						<time
							dateTime={payment.createdAt}
							className="text-sm text-neutral-600"
						>
							{t("created")}{" "}
							{format.dateTime(
								new Date(payment.createdAt),
								{
									dateStyle: "long",
									timeStyle: "short",
								},
							)}
						</time>
					</div>
					<PaymentStatusBadge
						status={payment.status}
						label={t(`statusLabel.${payment.status}`)}
					/>
				</div>

				<div className="space-y-2 border-t-2 border-black pt-4">
					<div className="text-sm font-semibold">
						{t("token")}
					</div>
					<div className="flex flex-wrap items-center gap-3">
						<code className="font-token border-2 border-black bg-golden-bell-100 px-3 py-1.5 text-lg font-bold">
							{payment.token}
						</code>
						<CopyButton
							value={payment.token}
							label={common("copy")}
							copiedLabel={common("copied")}
						/>
					</div>
					<p className="text-xs text-neutral-600">
						{t("tokenInstructions")}
					</p>
				</div>
			</Card>

			{payment.status === "NeedsReview" ? (
				<Card className="space-y-4 bg-orange-50">
					<CardTitle>
						{t("statusLabel.NeedsReview")}
					</CardTitle>
					<p className="text-sm">{t("review.explain")}</p>
					<div className="flex flex-wrap gap-2">
						<form action={confirmPaidAction}>
							<input
								type="hidden"
								name="id"
								value={payment.id}
							/>
							<Button type="submit">
								{t("review.confirm")}
							</Button>
						</form>
						<form action={dismissReviewAction}>
							<input
								type="hidden"
								name="id"
								value={payment.id}
							/>
							<Button type="submit" variant="outline">
								{t("review.dismiss")}
							</Button>
						</form>
					</div>
				</Card>
			) : null}

			<Card className="space-y-3">
				<CardTitle>{t("status")}</CardTitle>
				<dl className="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-2">
					<Row
						label={t("expires")}
						value={format.dateTime(
							new Date(payment.expiresAt),
							{
								dateStyle: "medium",
								timeStyle: "short",
							},
						)}
					/>
					<Row
						label={t("paidAt")}
						value={
							payment.paidAt
								? format.dateTime(
										new Date(payment.paidAt),
										{
											dateStyle: "medium",
											timeStyle: "short",
										},
									)
								: common("none")
						}
					/>
					<Row
						label={t("expectedIban")}
						value={
							payment.expectedPayerIban ??
							common("none")
						}
						mono={Boolean(payment.expectedPayerIban)}
					/>
					{payment.callbackUrl ? (
						<Row
							label={t("callbackUrl")}
							value={
								payment.callbackNotifiedAt
									? t("callbackDelivered")
									: t("callbackNotDelivered")
							}
						/>
					) : null}
				</dl>
			</Card>

			<PaymentActivity id={payment.id} />
		</div>
	)
}

function Row({
	label,
	value,
	mono,
}: {
	label: string
	value: string
	mono?: boolean
}) {
	return (
		<div>
			<dt className="font-semibold">{label}</dt>
			<dd
				className={
					mono ? "font-token break-all" : "break-words"
				}
			>
				{value}
			</dd>
		</div>
	)
}
