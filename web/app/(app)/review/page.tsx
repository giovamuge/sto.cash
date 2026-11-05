import { getFormatter, getTranslations } from "next-intl/server"

import { EmptyState, SectionRow } from "@/components/ui/section-parts"
import { ReviewActions } from "@/app/(app)/payments/review-actions"
import { PageLinks } from "@/components/page-links"
import { PollStatus } from "@/components/poll-status"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { formatAge } from "@/lib/age"
import { listPayments } from "@/lib/api/payments"
import { formatMoney } from "@/lib/format"

/**
 * Where ambiguity goes to be resolved by a person.
 *
 * A queue of its own rather than a filter on the ledger, because these rows
 * are not a subset to browse — each one is a question the system refused to
 * guess at, and leaving them mixed into a list is how they get ignored.
 */
export default async function ReviewPage({
	searchParams,
}: {
	searchParams: Promise<{ cursor?: string }>
}) {
	const t = await getTranslations("payments")
	const age = await getTranslations("age")
	const format = await getFormatter()
	const { cursor } = await searchParams

	const page = await listPayments({ status: "NeedsReview", cursor })
	const payments = page.items

	return (
		<>
			<PageHeader
				title={t("reviewTitle")}
				subtitle={t("reviewSubtitle")}
				aside={<PollStatus />}
			/>

			<PageBody>
				<Section
					title={t("reviewStrip")}
					tone="alert"
					drop="ember"
				>
					{payments.length === 0 ? (
						<EmptyState>{t("review.empty")}</EmptyState>
					) : (
						payments.map((payment) => (
							<SectionRow
								key={payment.id}
								className="grid items-center gap-5 p-4 sm:grid-cols-[1fr_220px]"
							>
								<div>
									<div className="text-lead font-bold">
										<span className="font-mono">
											{payment.token}
										</span>{" "}
										·{" "}
										{formatMoney(
											format,
											payment.amount,
											payment.currency,
										)}
									</div>
									<p className="mt-1 text-xs text-ink-700">
										{t("review.explain")}
									</p>
									<p className="mt-1 text-xs text-ink-600">
										{t("createdAgo", {
											age: formatAge(
												age,
												payment.createdAt,
											),
										})}
									</p>
								</div>
								<ReviewActions
									id={payment.id}
									name={
										payment.description ??
										payment.payerName ??
										payment.token
									}
									layout="fill"
								/>
							</SectionRow>
						))
					)}
				</Section>
				<PageLinks
					next={page.next}
					paged={Boolean(cursor)}
					href={(next) =>
						next
							? `/review?cursor=${encodeURIComponent(next)}`
							: "/review"
					}
				/>

				<MatchPrecedence />
			</PageBody>
		</>
	)
}

/**
 * Why a row is here rather than settled. The tiers are the reconciliation
 * rules themselves, in order, with the one that produced this queue drawn last
 * and in the inverse fill — it is the outcome, not another attempt.
 */
async function MatchPrecedence() {
	const t = await getTranslations("payments.review.precedence")

	const tiers = [
		{ key: "token", tone: "bg-honey" },
		{ key: "iban", tone: "bg-paper-50" },
		{ key: "window", tone: "bg-paper-50" },
		{ key: "review", tone: "bg-ink text-paper-100" },
	] as const

	return (
		<section className="rounded-section border-2 border-ink bg-paper-200 p-4">
			<h2 className="mb-2.5 font-mono text-2xs font-bold tracking-label">
				{t("title")}
			</h2>
			<div className="grid gap-2.5 sm:grid-cols-2 lg:grid-cols-4">
				{tiers.map((tier) => (
					<div
						key={tier.key}
						className={`rounded-tile border-2 border-ink p-3 text-xs ${tier.tone}`}
					>
						<strong>{t(`${tier.key}.title`)}</strong>
						<br />
						{t(`${tier.key}.body`)}
					</div>
				))}
			</div>
		</section>
	)
}
