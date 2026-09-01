import { notFound } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"

import {
	confirmPaidAction,
	dismissReviewAction,
} from "@/app/(app)/payments/actions"
import { PaymentActivity } from "@/app/(app)/payments/[id]/activity"
import { CopyButton } from "@/components/copy-button"
import { PollStatus } from "@/components/poll-status"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { Button, ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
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
		<>
			<PageHeader
				title={payment.token}
				subtitle={payment.payerName ?? undefined}
				aside={<PollStatus />}
			/>

			<PageBody>
				<div className="flex flex-wrap gap-2">
					<ButtonLink
						href="/payments"
						variant="outline"
						size="sm"
					>
						← {t("title")}
					</ButtonLink>
					{payment.status === "Pending" ? (
						<ButtonLink
							href={`/pay/${payment.token}`}
							target="_blank"
							rel="noopener noreferrer"
							variant="share"
							size="sm"
						>
							{t("openPayerPage")} →
						</ButtonLink>
					) : null}
				</div>

				<Section
					title={t("token").toUpperCase()}
					aside={
						<PaymentStatusBadge
							status={payment.status}
							label={t(`statusLabel.${payment.status}`)}
						/>
					}
				>
					<div className="flex flex-wrap items-center gap-5 p-4">
						<div>
							<div className="micro-label">
								{t("amount")}
							</div>
							<div className="font-mono text-3xl font-extrabold tabular-nums">
								{format.number(payment.amount, {
									style: "currency",
									currency: payment.currency,
								})}
							</div>
						</div>
						<div className="flex-1 border-l-2 border-ink pl-5">
							<div className="micro-label">
								{t("token")}
							</div>
							<div className="mt-1 flex flex-wrap items-center gap-3">
								<code className="rounded-xl border-2 border-ink bg-paper-200 px-3 py-1.5 font-mono text-lg font-bold text-ember">
									{payment.token}
								</code>
								<CopyButton
									value={payment.token}
									label={common("copy")}
									copiedLabel={common("copied")}
								/>
							</div>
							<p className="mt-2 text-[11px] text-ink-700">
								{t("tokenInstructions")}
							</p>
						</div>
					</div>

					<dl className="grid gap-x-6 gap-y-3 border-t-2 border-dashed border-paper-400 bg-paper-200 p-4 sm:grid-cols-2 lg:grid-cols-4">
						<Row
							label={t("created")}
							value={format.dateTime(
								new Date(payment.createdAt),
								{
									dateStyle: "medium",
									timeStyle: "short",
								},
							)}
						/>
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
					</dl>
				</Section>

				{payment.status === "NeedsReview" ? (
					<Section
						title={t("reviewStrip")}
						tone="alert"
						drop="ember"
					>
						<div className="flex flex-wrap items-center gap-4 p-4">
							<p className="flex-1 text-xs">
								{t("review.explain")}
							</p>
							<div className="flex gap-2">
								<form action={confirmPaidAction}>
									<input
										type="hidden"
										name="id"
										value={payment.id}
									/>
									<Button
										type="submit"
										variant="honey"
										size="sm"
									>
										{t("review.confirm")}
									</Button>
								</form>
								<form action={dismissReviewAction}>
									<input
										type="hidden"
										name="id"
										value={payment.id}
									/>
									<Button
										type="submit"
										variant="outline"
										size="sm"
									>
										{t("review.dismiss")}
									</Button>
								</form>
							</div>
						</div>
					</Section>
				) : null}

				<PaymentActivity id={payment.id} />
			</PageBody>
		</>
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
			<dt className="micro-label">{label}</dt>
			<dd
				className={
					mono
						? "mt-0.5 break-all font-mono text-xs"
						: "mt-0.5 break-words text-xs"
				}
			>
				{value}
			</dd>
		</div>
	)
}
