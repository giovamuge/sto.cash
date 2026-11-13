import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { AccountTile } from "@/app/(app)/payments/account-tile"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { EmptyState } from "@/components/ui/section-parts"
import { formatAge } from "@/lib/age"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { Payment } from "@/lib/api/types"
import { formatMoney } from "@/lib/format"

/**
 * Every request, one line each: its tile, who owes it and the token with the
 * account and age under the name, then how much and where it stands. The whole
 * line opens the request; deciding a review happens on its own screen.
 * Renders the rows only — the caller owns the section around them.
 */
export async function Ledger({
	payments,
	accounts,
	empty,
}: {
	payments: readonly Payment[]
	accounts: readonly PayoutAccount[]
	/** What an empty list says; the first-request invitation by default. */
	empty?: string
}) {
	const t = await getTranslations("payments")
	const age = await getTranslations("age")
	const format = await getFormatter()
	const byId = new Map(
		accounts.map((account) => [account.id, account]),
	)

	if (payments.length === 0) {
		return (
			<EmptyState
				className="border-t-1.5 border-paper-300"
				action={
					empty ? undefined : (
						<ButtonLink href="/payments/new">
							+ {t("new")}
						</ButtonLink>
					)
				}
			>
				{empty ?? t("empty")}
			</EmptyState>
		)
	}

	return (
		<ul>
			{payments.map((payment) => {
				const account = payment.payoutAccountId
					? byId.get(payment.payoutAccountId)
					: undefined
				const title =
					payment.payerName ??
					payment.description ??
					t("unnamed")

				return (
					<li
						key={payment.id}
						className="relative -mx-1.5 grid grid-cols-[34px_minmax(0,1fr)_auto_14px] items-center gap-3 rounded-row border-t-1.5 border-paper-300 px-1.5 py-2.5 hover:bg-paper-100"
					>
						<AccountTile account={account} />
						<div className="min-w-0">
							<Link
								href={`/payments/${payment.id}`}
								className="block truncate text-lead font-bold no-underline after:absolute after:inset-0"
							>
								{title}
							</Link>
							<div className="truncate text-meta text-ink-600">
								<span className="font-mono">
									{payment.token}
								</span>
								{[
									account?.displayName,
									t("ago", {
										age: formatAge(
											age,
											payment.createdAt,
										),
									}),
								]
									.filter(Boolean)
									.map((part) => ` · ${part}`)
									.join("")}
							</div>
						</div>
						<div className="flex flex-col items-end">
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
							className="font-bold text-paper-600"
						>
							›
						</span>
					</li>
				)
			})}
		</ul>
	)
}
