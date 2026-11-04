import { Suspense } from "react"
import { notFound } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"
import { SubmitButton } from "@/components/submit-button"

import {
	confirmPaidAction,
	dismissReviewAction,
} from "@/app/(app)/payments/actions"
import { PaymentActivity } from "@/app/(app)/payments/[id]/activity"
import { CollectionPanel } from "@/app/(app)/payments/[id]/collection-panel"
import { CopyButton } from "@/components/copy-button"
import { PollStatus } from "@/components/poll-status"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { SectionSkeleton } from "@/components/ui/skeleton"
import { ApiError } from "@/lib/api/client"
import {
	getPayment,
	getPaymentActivity,
	getPaymentNotices,
} from "@/lib/api/payments"
import { SharePanel } from "@/components/share/share-panel"
import { FormError, FormSuccess } from "@/components/ui/field"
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
	const common = await getTranslations("common")
	const format = await getFormatter()
	const [{ id }, { created, failed }] = await Promise.all([
		params,
		searchParams,
	])

	// The two secondary sections need only the id, so they start with the
	// payment instead of after it, and stream in behind it. A failed read is
	// null, said as such in the section, so nothing here can reject unseen.
	const activity = getPaymentActivity(id).catch(() => null)
	const notices = getPaymentNotices(id).catch(() => null)

	const payment = await getPayment(id).catch((error) => {
		// A payment belonging to someone else answers 404 as well — the API
		// scopes every lookup by owner, so there is nothing extra to check.
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})

	const amount = format.number(payment.amount, {
		style: "currency",
		currency: payment.currency,
	})

	return (
		<>
			<PageHeader
				title={payment.description ?? amount}
				subtitle={
					[
						payment.description ? amount : null,
						payment.payerName,
					]
						.filter(Boolean)
						.join(" · ") || undefined
				}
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

				<FormError
					messageKey={failed ? "common.genericError" : null}
				/>
				{created ? (
					<FormSuccess>✓ {t("createdBanner")}</FormSuccess>
				) : null}

				{payment.status === "Pending" ? (
					<Suspense fallback={<SectionSkeleton />}>
						<SharePanel
							title={share("requestTitle")}
							url={publicUrl(`/pay/${payment.token}`)}
							subject={share("requestSubject", {
								amount,
							})}
							message={
								payment.description
									? share("requestMessageFor", {
											amount,
											description:
												payment.description,
										})
									: share("requestMessage", {
											amount,
										})
							}
							hint={share("requestHint")}
						/>
					</Suspense>
				) : null}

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
								{amount}
							</div>
						</div>
						<div className="flex-1 border-l-2 border-ink pl-5">
							<div className="micro-label">
								{t("token")}
							</div>
							<div className="mt-1 flex flex-wrap items-center gap-3">
								<code className="rounded-xl border-2 border-ink bg-paper-50 px-3 py-1.5 font-mono text-lg font-bold text-ember">
									{payment.token}
								</code>
								<CopyButton
									value={payment.token}
									label={common("copy")}
									copiedLabel={common("copied")}
								/>
							</div>
							<p className="mt-2 text-xs text-ink-700">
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
									<SubmitButton
										variant="honey"
										size="sm"
									>
										{t("review.confirm")}
									</SubmitButton>
								</form>
								<form action={dismissReviewAction}>
									<input
										type="hidden"
										name="id"
										value={payment.id}
									/>
									<SubmitButton
										variant="outline"
										size="sm"
									>
										{t("review.dismiss")}
									</SubmitButton>
								</form>
							</div>
						</div>
					</Section>
				) : null}

				{/* A panel with nothing to show renders nothing, so its
				    placeholder is only worth drawing when it will not. */}
				<Suspense
					fallback={
						payment.status === "Pending" ||
						payment.status === "NeedsReview" ||
						payment.dueDate ? (
							<SectionSkeleton />
						) : null
					}
				>
					<CollectionPanel
						payment={payment}
						notices={notices}
					/>
				</Suspense>

				<Suspense fallback={<SectionSkeleton />}>
					<PaymentActivity events={activity} />
				</Suspense>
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
