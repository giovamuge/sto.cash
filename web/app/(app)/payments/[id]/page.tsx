import { Suspense } from "react"
import { notFound } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"

import { markPaidAction } from "@/app/(app)/payments/status-actions"
import { PaymentActivity } from "@/app/(app)/payments/[id]/activity"
import { CollectionPanel } from "@/app/(app)/payments/[id]/collection-panel"
import { BlockSkeleton } from "@/app/(app)/payments/[id]/detail-block"
import { Facts } from "@/app/(app)/payments/[id]/facts"
import { PayLink } from "@/app/(app)/payments/[id]/pay-link"
import { CheckMark } from "@/app/(app)/payments/check-mark"
import { Panel } from "@/app/(app)/payments/panel"
import { ReviewActions } from "@/app/(app)/payments/review-actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { FormError } from "@/components/ui/field"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { ApiError } from "@/lib/api/client"
import {
	getPayment,
	getPaymentActivity,
	getPaymentNotices,
} from "@/lib/api/payments"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { formatMoney } from "@/lib/format"
import { publicUrl } from "@/lib/public-url"

export default async function PaymentPage({
	params,
	searchParams,
}: {
	params: Promise<{ id: string }>
	searchParams: Promise<{ created?: string; failed?: string }>
}) {
	const t = await getTranslations("payments")
	const share = await getTranslations("share")
	const collection = await getTranslations("collection")
	const format = await getFormatter()
	const [{ id }, { created, failed }] = await Promise.all([
		params,
		searchParams,
	])

	// The two secondary parts need only the id, so they start with the
	// payment instead of after it, and stream in behind it. A failed read is
	// null, said as such in the part, so nothing here can reject unseen.
	const activity = getPaymentActivity(id).catch(() => null)
	const notices = getPaymentNotices(id).catch(() => null)
	const accounts = listPayoutAccounts().catch(() => [])

	const payment = await getPayment(id).catch((error) => {
		// A payment belonging to someone else answers 404 as well — the API
		// scopes every lookup by owner, so there is nothing extra to check.
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})

	const account = (await accounts).find(
		(candidate) => candidate.id === payment.payoutAccountId,
	)
	const amount = formatMoney(
		format,
		payment.amount,
		payment.currency,
	)
	const title =
		payment.payerName ?? payment.description ?? t("unnamed")
	const pending = payment.status === "Pending"
	const review = payment.status === "NeedsReview"

	return (
		<>
			<PageHeader
				title={title}
				back={{ href: "/payments", label: t("title") }}
			/>

			<PageBody>
				<FormError
					messageKey={failed ? "common.genericError" : null}
				/>
				{created ? (
					<p
						role="status"
						className="flex items-center gap-2.5 font-bold"
					>
						<CheckMark />
						{t("createdBanner")}
					</p>
				) : null}

				<Panel
					srTitle={t("detailTitle")}
					className="px-5 pb-3.5 pt-5"
				>
					<div className="flex flex-wrap items-end justify-between gap-2.5">
						<div>
							<p className="text-display-xl font-bold leading-tight tracking-display tabular-nums">
								{amount}
							</p>
							<p className="mt-1.5 flex items-center gap-2 text-body">
								<PaymentStatusBadge
									status={payment.status}
									label={t(
										`statusLabel.${payment.status}`,
									)}
								/>
								<span className="text-ink-600">
									· {title}
								</span>
							</p>
						</div>
						{review ? (
							<ReviewActions
								id={payment.id}
								name={title}
							/>
						) : null}
					</div>
					{review ? (
						<p className="mt-2.5 text-meta text-ember-600">
							{t("review.explain")}
						</p>
					) : null}

					<div className="mt-4.5 grid grid-cols-[repeat(auto-fit,minmax(260px,1fr))] gap-x-8 border-t-2 border-ink pt-1.5">
						<div>
							<Facts
								payment={payment}
								account={account}
							/>
							{pending ? (
								<div className="-ml-1 mt-3">
									<ConfirmSubmit
										action={markPaidAction}
										fields={{ id: payment.id }}
										label={t("markPaidManual")}
										confirm={collection(
											"markPaidConfirm",
										)}
										keep={collection("keep")}
									/>
								</div>
							) : null}
							{payment.status === "Paid" ? (
								<p className="mt-3 text-meta text-ink-600">
									{t("paidNote")}
								</p>
							) : null}
						</div>
						{pending ? (
							// What a request waiting to be paid is for: on
							// a phone, where the two columns stack, the
							// link comes before the facts about it.
							<div className="order-first sm:order-none">
								<PayLink
									url={publicUrl(
										`/pay/${payment.token}`,
									)}
									previewHref={`/pay/${payment.token}`}
									subject={share("requestSubject", {
										amount,
									})}
									message={
										payment.description
											? share(
													"requestMessageFor",
													{
														amount,
														description:
															payment.description,
													},
												)
											: share(
													"requestMessage",
													{
														amount,
													},
												)
									}
								/>
							</div>
						) : null}
					</div>

					{/* A part with nothing to show renders nothing, so its
					    placeholder is only worth drawing when it will not. */}
					<Suspense
						fallback={
							pending || review || payment.dueDate ? (
								<BlockSkeleton />
							) : null
						}
					>
						<CollectionPanel
							payment={payment}
							notices={notices}
						/>
					</Suspense>

					<Suspense fallback={<BlockSkeleton />}>
						<PaymentActivity events={activity} />
					</Suspense>
				</Panel>
			</PageBody>
		</>
	)
}
