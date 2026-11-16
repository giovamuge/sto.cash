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
	const t = await getTranslations("payments")
	const format = await getFormatter()

	if (!summary) {
		return null
	}

	const stats = [
		{
			key: "pending",
			label: t("statPending", {
				count: summary.paymentsByStatus.Pending,
			}),
			total: summary.toCollect[0],
		},
		{
			key: "collected",
			label: t("statCollected"),
			total: summary.collected[0],
		},
	]

	return (
		<dl className="flex flex-wrap gap-x-9 gap-y-2 pb-3.5 pt-3">
			{stats.map((stat) => (
				<div key={stat.key}>
					<dt className="text-meta font-semibold text-ink-600">
						{stat.label}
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
