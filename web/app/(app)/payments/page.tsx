import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { Ledger } from "@/app/(app)/payments/ledger"
import { PollStatus } from "@/components/poll-status"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { pillClasses } from "@/components/ui/pill"
import { listPayments } from "@/lib/api/payments"
import { PageLinks } from "@/components/page-links"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getSummary } from "@/lib/api/summary"
import type { PaymentStatus } from "@/lib/api/types"

const FILTERS = [
	"all",
	"Pending",
	"Paid",
	"NeedsReview",
	"Expired",
] as const

export default async function PaymentsPage({
	searchParams,
}: {
	searchParams: Promise<{ status?: string; cursor?: string }>
}) {
	const t = await getTranslations("payments")
	const { status, cursor } = await searchParams

	const active = FILTERS.includes(
		status as (typeof FILTERS)[number],
	)
		? (status as PaymentStatus)
		: undefined

	// One page of the list; the review count is the summary the layout
	// already read, and `cache` makes it free.
	const [page, accounts, summary] = await Promise.all([
		listPayments({ status: active, cursor }),
		listPayoutAccounts(),
		getSummary().catch(() => null),
	])
	const toReview = summary?.needingReview ?? 0

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={
					<div className="flex flex-wrap items-center gap-3">
						<PollStatus />
						<ButtonLink href="/payments/new" size="lg">
							+ {t("new")}
						</ButtonLink>
					</div>
				}
			/>

			<PageBody>
				{toReview > 0 ? (
					<Link
						href="/review"
						className="press flex items-center justify-between gap-3 rounded-tile border-3 border-ink bg-ember-600 px-4 py-3 text-sm font-bold text-paper-50 no-underline"
					>
						<span>
							{t("reviewBanner", { count: toReview })}
						</span>
						<span aria-hidden="true">→</span>
					</Link>
				) : null}
				<Link
					href="/payments/recurring"
					className={pillClasses({
						className: "flex w-fit items-center gap-2",
					})}
				>
					↻ {t("recurringLink")} →
				</Link>

				<nav
					aria-label={t("filterLabel")}
					className="-mb-1 flex flex-wrap gap-2"
				>
					{FILTERS.map((filter) => {
						const selected =
							filter === "all"
								? !active
								: filter === active
						return (
							<Link
								key={filter}
								href={
									filter === "all"
										? "/payments"
										: `/payments?status=${filter}`
								}
								aria-current={
									selected ? "page" : undefined
								}
								className={pillClasses({
									selected,
									className: "py-1",
								})}
							>
								{t(`filter.${filter}`)}
							</Link>
						)
					})}
				</nav>

				<Ledger payments={page.items} accounts={accounts} />
				<PageLinks
					next={page.next}
					paged={Boolean(cursor)}
					href={(next) => {
						const query = new URLSearchParams()
						if (active) {
							query.set("status", active)
						}
						if (next) {
							query.set("cursor", next)
						}
						const text = query.toString()
						return text
							? `/payments?${text}`
							: "/payments"
					}}
				/>
			</PageBody>
		</>
	)
}
