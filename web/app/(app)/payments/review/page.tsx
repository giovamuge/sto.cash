import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { CheckMark } from "@/app/(app)/payments/check-mark"
import { Panel } from "@/app/(app)/payments/panel"
import { ReviewActions } from "@/app/(app)/payments/review-actions"
import { HowWeMatch } from "@/app/(app)/payments/review/how-we-match"
import { PageLinks } from "@/components/page-links"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { formatAge } from "@/lib/age"
import { listPayments } from "@/lib/api/payments"
import { listPayoutAccounts } from "@/lib/api/payouts"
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
	const nav = await getTranslations("nav")
	const age = await getTranslations("age")
	const format = await getFormatter()
	const { cursor } = await searchParams

	const [page, accounts] = await Promise.all([
		listPayments({ status: "NeedsReview", cursor }),
		listPayoutAccounts().catch(() => []),
	])
	const payments = page.items
	const accountName = new Map(
		accounts.map((account) => [account.id, account.displayName]),
	)

	return (
		<>
			<PageHeader
				title={t("reviewTitle")}
				back={{ href: "/payments", label: nav("payments") }}
			/>

			<PageBody>
				<Panel srTitle={t("reviewTitle")} className="pt-1">
					{payments.length === 0 ? (
						<div className="flex items-center gap-3.5 border-b-1.5 border-paper-300 py-6">
							<CheckMark size={44} />
							<div>
								<p className="text-callout font-bold">
									{t("review.emptyTitle")}
								</p>
								<p className="text-meta text-ink-600">
									{t("review.empty")}
								</p>
							</div>
						</div>
					) : (
						<ul>
							{payments.map((payment) => {
								const title =
									payment.payerName ??
									payment.description ??
									t("unnamed")
								const account =
									payment.payoutAccountId
										? accountName.get(
												payment.payoutAccountId,
											)
										: undefined
								return (
									<li
										key={payment.id}
										className="flex flex-wrap items-center gap-x-4 gap-y-2.5 border-b-1.5 border-paper-300 py-3.5"
									>
										<Link
											href={`/payments/${payment.id}`}
											className="min-w-0 flex-[1_1_280px] no-underline"
										>
											<span className="flex flex-wrap items-baseline gap-x-2.5">
												<span className="text-display-xs font-bold tracking-title tabular-nums">
													{formatMoney(
														format,
														payment.amount,
														payment.currency,
													)}
												</span>
												<span className="font-semibold">
													{title}
												</span>
												<span className="text-meta text-ink-600">
													<span className="font-mono">
														{
															payment.token
														}
													</span>
													{[
														account,
														t("ago", {
															age: formatAge(
																age,
																payment.createdAt,
															),
														}),
													]
														.filter(
															Boolean,
														)
														.map(
															(part) =>
																` · ${part}`,
														)
														.join("")}
												</span>
											</span>
											<span className="mt-1 block text-meta text-ember-600">
												{t("review.explain")}
											</span>
										</Link>
										<ReviewActions
											id={payment.id}
											name={title}
										/>
									</li>
								)
							})}
						</ul>
					)}
					<HowWeMatch />
				</Panel>
				<PageLinks
					next={page.next}
					paged={Boolean(cursor)}
					href={(next) =>
						next
							? `/payments/review?cursor=${encodeURIComponent(next)}`
							: "/payments/review"
					}
				/>
			</PageBody>
		</>
	)
}
