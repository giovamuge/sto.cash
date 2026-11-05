import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import {
	EmptyState,
	RowIcon,
	SectionRow,
} from "@/components/ui/section-parts"
import { formatMoney } from "@/lib/format"
import { ReviewActions } from "@/app/(app)/payments/review-actions"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { Section } from "@/components/ui/section"
import { formatAge } from "@/lib/age"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { Payment } from "@/lib/api/types"

const ICON_TONE = {
	Pending: "honey",
	Paid: "moss",
	NeedsReview: "tangerine",
	Expired: "paper",
	Failed: "paper",
} as const

/**
 * Every request, one line each, readable on a phone without scrolling
 * sideways: what it is for and who owes it on the left, how much and where it
 * stands on the right. The whole line opens the payment; the only actions on
 * the line itself are the two a person must take — deciding a review.
 */
export async function Ledger({
	payments,
	accounts,
	title,
	aside,
}: {
	payments: readonly Payment[]
	accounts: readonly PayoutAccount[]
	/** The strip's label and right-hand side; the full ledger's by default. */
	title?: string
	aside?: React.ReactNode
}) {
	const t = await getTranslations("payments")
	const age = await getTranslations("age")
	const format = await getFormatter()

	const accountName = new Map(
		accounts.map((account) => [account.id, account.displayName]),
	)

	return (
		<Section
			title={title ?? t("ledgerTitle")}
			aside={
				aside ?? (
					<span className="font-medium text-ink-600">
						{t("rows", { count: payments.length })}
					</span>
				)
			}
		>
			{payments.length === 0 ? (
				<EmptyState
					action={
						<ButtonLink href="/payments/new">
							+ {t("new")}
						</ButtonLink>
					}
				>
					{t("empty")}
				</EmptyState>
			) : (
				<ul>
					{payments.map((payment) => {
						const title =
							payment.description ??
							payment.payerName ??
							payment.token
						const detail = [
							payment.description
								? payment.payerName
								: null,
							payment.payoutAccountId
								? accountName.get(
										payment.payoutAccountId,
									)
								: null,
							formatAge(age, payment.createdAt),
						]
							.filter(Boolean)
							.join(" · ")

						return (
							<SectionRow
								as="li"
								key={payment.id}
								className="relative p-0 transition-colors hover:bg-paper-100"
							>
								<div className="flex items-center gap-3 px-4 py-3">
									<RowIcon
										tone={
											ICON_TONE[payment.status]
										}
									>
										{title
											.charAt(0)
											.toUpperCase()}
									</RowIcon>
									<div className="min-w-0 flex-1">
										<Link
											href={`/payments/${payment.id}`}
											className="block truncate text-lead font-bold no-underline after:absolute after:inset-0"
										>
											{title}
										</Link>
										<div className="truncate text-meta text-ink-600">
											{detail}
										</div>
									</div>
									<div className="flex flex-col items-end gap-1">
										<span className="text-lead font-bold tabular-nums">
											{formatMoney(
												format,
												payment.amount,
												payment.currency,
											)}
										</span>
										<PaymentStatusBadge
											status={payment.status}
											label={t(
												`statusLabel.${payment.status}`,
											)}
										/>
									</div>
									<span
										aria-hidden="true"
										className="font-bold text-ink-600"
									>
										›
									</span>
								</div>
								{payment.status === "NeedsReview" ? (
									<ReviewActions
										id={payment.id}
										name={title}
										layout="row"
									/>
								) : null}
							</SectionRow>
						)
					})}
				</ul>
			)}
		</Section>
	)
}
