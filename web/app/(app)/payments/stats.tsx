import { getTranslations } from "next-intl/server"

import { StatusLabel } from "@/components/ui/badge"
import type { OwnerSummary } from "@/lib/api/summary"

/**
 * The two figures worth a glance above the requests: how many are waiting and
 * how many were settled. They are the counts the API already keeps in the
 * summary, so the page reads nothing extra to show them.
 */
export async function PaymentStats({
	summary,
}: {
	summary: OwnerSummary
}) {
	const t = await getTranslations("payments.filter")

	const stats = [
		{
			tone: "pending",
			label: t("Pending"),
			value: summary.paymentsByStatus.Pending,
		},
		{
			tone: "paid",
			label: t("Paid"),
			value: summary.paymentsByStatus.Paid,
		},
	] as const

	return (
		<dl className="flex flex-wrap gap-x-9 gap-y-2 rounded-section border-2 border-ink bg-paper-50 px-4 py-3.5">
			{stats.map((stat) => (
				<div key={stat.tone}>
					<dt>
						<StatusLabel
							tone={stat.tone}
							className="font-semibold text-ink-600"
						>
							{stat.label}
						</StatusLabel>
					</dt>
					<dd className="text-stat font-bold leading-tight tracking-display tabular-nums">
						{stat.value}
					</dd>
				</div>
			))}
		</dl>
	)
}
