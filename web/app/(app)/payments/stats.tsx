import { getFormatter, getTranslations } from "next-intl/server"

import type { OwnerSummary } from "@/lib/api/summary"
import { formatMoney } from "@/lib/format"

/**
 * The two figures worth a glance above the requests: what is still to
 * collect and what came in over the last thirty days. They are the totals the
 * API already keeps in the summary, so the page reads nothing extra. Like the
 * app, each shows the currency with most requests; no summary, no stats.
 */
export async function PaymentStats({
	summary,
}: {
	summary: OwnerSummary | null
}) {
	const t = await getTranslations("home")
	const format = await getFormatter()

	if (!summary) {
		return null
	}

	const stats = [
		{
			key: "toCollect",
			label: t("toCollect"),
			total: summary.toCollect[0],
			count: t("openCount", {
				count: summary.paymentsByStatus.Pending,
			}),
		},
		{
			key: "collected",
			label: t("collected"),
			total: summary.collected[0],
			count: t("paidCount", {
				count: summary.collected.reduce(
					(sum, item) => sum + item.count,
					0,
				),
			}),
		},
	]

	return (
		<dl className="flex flex-wrap gap-x-9 gap-y-3 rounded-section border-2 border-ink bg-paper-50 px-4 py-3.5">
			{stats.map((stat) => (
				<div key={stat.key}>
					<dt className="text-meta font-semibold text-ink-600">
						{stat.label} · {stat.count}
					</dt>
					<dd className="text-stat font-bold leading-tight tracking-display tabular-nums">
						{formatMoney(
							format,
							stat.total?.amount ?? 0,
							stat.total?.currency ?? "EUR",
						)}
					</dd>
				</div>
			))}
		</dl>
	)
}
