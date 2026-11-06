import Link from "next/link"
import { getTranslations } from "next-intl/server"

import {
	SEGMENT_TRACK,
	segmentClasses,
} from "@/app/(app)/payments/segmented"
import type { OwnerSummary } from "@/lib/api/summary"
import type { PaymentStatus } from "@/lib/api/types"

export const FILTERS = [
	"all",
	"Pending",
	"Paid",
	"NeedsReview",
	"Expired",
] as const

/**
 * The design's segmented control: a track with a 2px ink rule, the chosen
 * segment white with a hairline ring, and the count of each beside its label.
 * Links, not buttons, so a filter is an address that can be shared or reloaded.
 */
export async function StatusFilter({
	active,
	summary,
}: {
	active: PaymentStatus | undefined
	summary: OwnerSummary | null
}) {
	const t = await getTranslations("payments")

	return (
		<nav
			aria-label={t("filterLabel")}
			className={SEGMENT_TRACK}
		>
			{FILTERS.map((filter) => {
				const selected =
					filter === "all" ? !active : filter === active
				const count = summary
					? filter === "all"
						? summary.payments
						: summary.paymentsByStatus[filter]
					: null
				return (
					<Link
						key={filter}
						href={
							filter === "all"
								? "/payments"
								: `/payments?status=${filter}`
						}
						aria-current={selected ? "page" : undefined}
						className={segmentClasses(selected)}
					>
						{t(`filter.${filter}`)}
						{count === null ? null : (
							<span className="ml-1 text-ink-600">
								{count}
							</span>
						)}
					</Link>
				)
			})}
		</nav>
	)
}
