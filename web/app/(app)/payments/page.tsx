import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { PaymentStatusBadge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card } from "@/components/ui/card"
import { listPayments } from "@/lib/api/payments"
import type { PaymentStatus } from "@/lib/api/types"

const FILTERS: (PaymentStatus | "all")[] = [
	"all",
	"Pending",
	"Paid",
	"NeedsReview",
	"Expired",
]

export default async function PaymentsPage({
	searchParams,
}: {
	searchParams: Promise<{ status?: string }>
}) {
	const t = await getTranslations("payments")
	const format = await getFormatter()
	const { status } = await searchParams

	const active = FILTERS.includes(status as PaymentStatus)
		? (status as PaymentStatus)
		: undefined

	const payments = await listPayments(active)

	return (
		<div className="space-y-6">
			<div className="flex flex-wrap items-center justify-between gap-3">
				<h1 className="text-2xl font-extrabold">
					{t("title")}
				</h1>
				<Link href="/payments/new">
					<Button>{t("new")}</Button>
				</Link>
			</div>

			<nav className="flex flex-wrap gap-2">
				{FILTERS.map((filter) => {
					const selected =
						filter === "all" ? !active : filter === active
					return (
						<Link
							key={filter}
							href={
								filter === "all"
									? "/payments"
									: `/payments?status=${filter}`
							}
							className={
								selected
									? "border-2 border-black bg-golden-bell-300 px-3 py-1 text-xs font-bold"
									: "border-2 border-black bg-white px-3 py-1 text-xs font-bold hover:bg-golden-bell-100"
							}
						>
							{t(`filter.${filter}`)}
						</Link>
					)
				})}
			</nav>

			{payments.length === 0 ? (
				<Card>
					<p className="text-sm text-neutral-700">
						{t("empty")}
					</p>
				</Card>
			) : (
				<ul className="space-y-3">
					{payments.map((payment) => (
						<li key={payment.id}>
							<Link
								href={`/payments/${payment.id}`}
								className="card-nbrtlsm flex flex-wrap items-center gap-x-5 gap-y-2 p-4 tap-nbrtlsm"
							>
								<span className="font-token text-sm font-bold">
									{payment.token}
								</span>
								<span className="text-lg font-extrabold tabular-nums">
									{format.number(payment.amount, {
										style: "currency",
										currency: payment.currency,
									})}
								</span>
								<span className="ml-auto flex items-center gap-3">
									<time
										dateTime={payment.createdAt}
										className="text-xs text-neutral-600"
									>
										{format.dateTime(
											new Date(
												payment.createdAt,
											),
											{ dateStyle: "medium" },
										)}
									</time>
									<PaymentStatusBadge
										status={payment.status}
										label={t(
											`statusLabel.${payment.status}`,
										)}
									/>
								</span>
							</Link>
						</li>
					))}
				</ul>
			)}
		</div>
	)
}
