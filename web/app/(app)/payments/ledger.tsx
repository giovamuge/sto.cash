import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"
import { SubmitButton } from "@/components/submit-button"

import {
	confirmPaidAction,
	dismissReviewAction,
} from "@/app/(app)/payments/actions"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { Section } from "@/components/ui/section"
import { formatAge } from "@/lib/age"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { Payment } from "@/lib/api/types"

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
	const format = await getFormatter()

	const accountName = new Map(
		accounts.map((account) => [account.id, account.displayName]),
	)

	return (
		<Section
			title={(title ?? t("ledgerTitle")).toUpperCase()}
			aside={
				aside ?? (
					<span className="font-medium text-ink-600">
						{t("rows", { count: payments.length })}
					</span>
				)
			}
		>
			{payments.length === 0 ? (
				<div className="flex flex-col items-center gap-3 px-4 py-10 text-center">
					<p className="text-xs text-ink-600">
						{t("empty")}
					</p>
					<ButtonLink href="/payments/new">
						+ {t("new")}
					</ButtonLink>
				</div>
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
							formatAge(payment.createdAt),
						]
							.filter(Boolean)
							.join(" · ")

						return (
							<li
								key={payment.id}
								className="relative border-b border-paper-300 transition-colors last:border-b-0 hover:bg-paper-100"
							>
								<div className="flex items-center gap-3 px-4 py-3">
									<div className="min-w-0 flex-1">
										<Link
											href={`/payments/${payment.id}`}
											className="block truncate text-sm font-bold no-underline after:absolute after:inset-0"
										>
											{title}
										</Link>
										<div className="truncate text-xs text-ink-600">
											{detail}
										</div>
									</div>
									<div className="flex flex-col items-end gap-1">
										<span className="font-mono text-sm font-bold tabular-nums">
											{format.number(
												payment.amount,
												{
													style: "currency",
													currency:
														payment.currency,
												},
											)}
										</span>
										<PaymentStatusBadge
											status={payment.status}
											label={t(
												`statusLabel.${payment.status}`,
											)}
										/>
									</div>
								</div>
								{payment.status === "NeedsReview" ? (
									<div className="relative z-10 flex justify-end gap-2 px-4 pb-3">
										<RowAction
											action={
												dismissReviewAction
											}
											id={payment.id}
											label={t("dismissShort")}
											variant="outline"
										/>
										<RowAction
											action={confirmPaidAction}
											id={payment.id}
											label={t("confirmShort")}
											variant="honey"
										/>
									</div>
								) : null}
							</li>
						)
					})}
				</ul>
			)}
		</Section>
	)
}

function RowAction({
	action,
	id,
	label,
	variant,
}: {
	action: (formData: FormData) => Promise<void>
	id: string
	label: string
	variant: "honey" | "outline"
}) {
	return (
		<form action={action}>
			<input type="hidden" name="id" value={id} />
			<SubmitButton variant={variant} size="xs">
				{label}
			</SubmitButton>
		</form>
	)
}
