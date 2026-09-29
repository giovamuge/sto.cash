import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { Ledger } from "@/app/(app)/payments/ledger"
import { PollStatus } from "@/components/poll-status"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { cn } from "@/lib/cn"
import { listPayments } from "@/lib/api/payments"
import { listPayoutAccounts } from "@/lib/api/payouts"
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
	searchParams: Promise<{ status?: string }>
}) {
	const t = await getTranslations("payments")
	const { status } = await searchParams

	const active = FILTERS.includes(
		status as (typeof FILTERS)[number],
	)
		? (status as PaymentStatus)
		: undefined

	// The unfiltered list is already read by the layout for the sidebar
	// counts, and `cache` makes this second read free.
	const [payments, accounts, all] = await Promise.all([
		listPayments(active),
		listPayoutAccounts(),
		listPayments(),
	])
	const toReview = all.filter(
		(payment) => payment.status === "NeedsReview",
	).length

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
						className="press flex items-center justify-between gap-3 rounded-[14px] border-3 border-ink bg-ember-600 px-4 py-3 text-sm font-bold text-paper-50 no-underline"
					>
						<span>
							{t("reviewBanner", { count: toReview })}
						</span>
						<span aria-hidden="true">→</span>
					</Link>
				) : null}
				<Link
					href="/payments/recurring"
					className="press flex w-fit items-center gap-2 rounded-full border-2 border-ink bg-paper-50 px-3 py-1.5 text-xs font-bold no-underline hover:bg-honey"
				>
					↻ {t("recurringLink")} →
				</Link>

				<nav className="-mb-1 flex flex-wrap gap-2">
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
								className={cn(
									"press rounded-full border-2 border-ink px-3 py-1 text-[11px] font-bold no-underline",
									selected
										? "bg-ink text-paper-100"
										: "bg-paper-50 text-ink hover:bg-honey",
								)}
							>
								{t(`filter.${filter}`)}
							</Link>
						)
					})}
				</nav>

				<Ledger payments={payments} accounts={accounts} />
			</PageBody>
		</>
	)
}
