import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import {
	confirmPaidAction,
	dismissReviewAction,
} from "@/app/(app)/payments/actions"
import { PaymentStatusBadge } from "@/components/ui/badge"
import { Button, ButtonLink } from "@/components/ui/button"
import { Section } from "@/components/ui/section"
import { formatAge } from "@/lib/age"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { Payment } from "@/lib/api/types"

/**
 * One grid template, declared once and used by both the head and every row, so
 * a column can never drift between them.
 */
const COLUMNS =
	"grid grid-cols-[90px_74px_minmax(0,1fr)_82px_86px_48px_104px]"

export async function Ledger({
	payments,
	accounts,
}: {
	payments: readonly Payment[]
	accounts: readonly PayoutAccount[]
}) {
	const t = await getTranslations("payments")
	const format = await getFormatter()

	const accountName = new Map(
		accounts.map((account) => [account.id, account.displayName]),
	)

	return (
		<Section
			title="PAYMENTS LEDGER"
			aside={
				<span className="font-medium text-ink-600">
					{t("rows", { count: payments.length })}
				</span>
			}
		>
			{payments.length === 0 ? (
				<p className="px-4 py-10 text-center text-xs text-ink-600">
					{t("empty")}
				</p>
			) : (
				<div className="min-w-[760px] overflow-x-auto">
					<div
						className={`${COLUMNS} border-b-2 border-ink bg-paper-200 text-[10px] uppercase tracking-[0.08em] text-ink-600`}
					>
						<div className="px-3 py-2">{t("token")}</div>
						<div className="px-3 py-2">{t("amount")}</div>
						<div className="px-3 py-2">
							{t("payerName")}
						</div>
						<div className="px-3 py-2">
							{t("account")}
						</div>
						<div className="px-3 py-2">{t("status")}</div>
						<div className="px-3 py-2">{t("age")}</div>
						<div className="px-3 py-2">
							{t("actions")}
						</div>
					</div>

					{payments.map((payment) => (
						<div
							key={payment.id}
							className={`${COLUMNS} min-w-0 items-center border-b border-paper-300 last:border-b-0 transition-colors hover:bg-paper-100`}
						>
							<Link
								href={`/payments/${payment.id}`}
								className="truncate px-2 py-3 font-mono text-[11px] font-bold no-underline"
							>
								{payment.token}
							</Link>
							<div className="overflow-hidden px-2 py-3 text-xs">
								{format.number(payment.amount, {
									style: "currency",
									currency: payment.currency,
								})}
							</div>
							<div className="truncate px-2 py-3 text-xs text-ink-700">
								{payment.payerName ?? "—"}
							</div>
							<div className="truncate px-2 py-3 text-[11px] text-ink-700">
								{(payment.payoutAccountId &&
									accountName.get(
										payment.payoutAccountId,
									)) ??
									"—"}
							</div>
							<div className="px-2 py-3">
								<PaymentStatusBadge
									status={payment.status}
									label={t(
										`statusLabel.${payment.status}`,
									)}
								/>
							</div>
							<div className="px-2 py-3 text-[11px] text-ink-600">
								{formatAge(payment.createdAt)}
							</div>
							<div className="flex flex-wrap gap-1 px-2 py-2">
								{payment.status === "NeedsReview" ? (
									<>
										<RowAction
											action={confirmPaidAction}
											id={payment.id}
											label={t("confirmShort")}
											variant="honey"
										/>
										<RowAction
											action={
												dismissReviewAction
											}
											id={payment.id}
											label={t("dismissShort")}
											variant="outline"
										/>
									</>
								) : null}
								{payment.status === "Pending" ? (
									<ButtonLink
										href={`/pay/${payment.token}`}
										target="_blank"
										rel="noopener noreferrer"
										variant="outline"
										size="xs"
										className="hover:border-ember hover:bg-ember hover:text-white"
									>
										{t("shareShort")}
									</ButtonLink>
								) : null}
							</div>
						</div>
					))}
				</div>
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
			<Button type="submit" variant={variant} size="xs">
				{label}
			</Button>
		</form>
	)
}
