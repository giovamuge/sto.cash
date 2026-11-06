import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { Ledger } from "@/app/(app)/payments/ledger"
import { Panel } from "@/app/(app)/payments/panel"
import { ReviewBanner } from "@/app/(app)/payments/review-banner"
import { PaymentStats } from "@/app/(app)/payments/stats"
import {
	FILTERS,
	StatusFilter,
} from "@/app/(app)/payments/status-filter"
import { PageLinks } from "@/components/page-links"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { me } from "@/lib/api/auth"
import { listPayments } from "@/lib/api/payments"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getSummary } from "@/lib/api/summary"
import type { PaymentStatus } from "@/lib/api/types"

export default async function PaymentsPage({
	searchParams,
}: {
	searchParams: Promise<{ status?: string; cursor?: string }>
}) {
	const t = await getTranslations("payments")
	const { status, cursor } = await searchParams

	const active = FILTERS.includes(status as (typeof FILTERS)[number])
		? (status as PaymentStatus)
		: undefined

	// One page of the list; the counts are the summary the layout already
	// read, and `cache` makes it free.
	const [page, accounts, summary, user] = await Promise.all([
		listPayments({ status: active, cursor }),
		listPayoutAccounts(),
		getSummary().catch(() => null),
		me().catch(() => null),
	])
	const toReview = summary?.needingReview ?? 0
	const firstName = user?.displayName?.trim().split(/\s+/)[0]

	return (
		<>
			<PageHeader
				eyebrow={
					firstName
						? t("greeting", { name: firstName })
						: t("greetingPlain")
				}
				title={t("title")}
				aside={
					<ButtonLink href="/payments/new">
						+ {t("new")}
					</ButtonLink>
				}
			/>

			<PageBody>
				{toReview > 0 ? <ReviewBanner count={toReview} /> : null}

				<Panel labelledBy="requests-title">
					<PaymentStats summary={summary} />
					<div className="flex flex-wrap items-center justify-between gap-2.5 border-t-2 border-ink py-3">
						<h2
							id="requests-title"
							className="text-title font-bold"
						>
							{t("ledgerTitle")}
						</h2>
						<StatusFilter active={active} summary={summary} />
					</div>
					<Ledger
						payments={page.items}
						accounts={accounts}
						empty={active ? t("emptyFilter") : undefined}
					/>
					<Link
						href="/payments/recurring"
						className="block border-t-1.5 border-paper-300 py-3 text-body font-bold no-underline hover:underline"
					>
						{t("recurringLink")} ›
					</Link>
				</Panel>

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
