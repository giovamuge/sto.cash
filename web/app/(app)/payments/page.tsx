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

	const [payments, accounts] = await Promise.all([
		listPayments(active),
		listPayoutAccounts(),
	])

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
