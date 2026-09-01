import Link from "next/link"
import { getTranslations } from "next-intl/server"

import {
	deletePayoutMethodAction,
	setDefaultPayoutMethodAction,
} from "@/app/(app)/payout-methods/actions"
import { SourceChip } from "@/components/ui/badge"
import { Button, ButtonLink } from "@/components/ui/button"
import { bankFromIban, formatIban } from "@/lib/banks/from-iban"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { NotificationSource } from "@/lib/api/types"
import { primaryMethodOf } from "@/lib/payouts/method"

/**
 * One account, and — inset beneath it — the senders whose mail confirms money
 * arriving into it.
 *
 * Those two used to live on separate pages, which is what made the product
 * confusing: an account with no source collects money that never reconciles,
 * and nothing on either page said so. Here the account states its own
 * reconciliation, so the gap is visible where it matters.
 */
export async function AccountRow({
	account,
	sources,
}: {
	account: PayoutAccount
	sources: readonly NotificationSource[]
}) {
	const t = await getTranslations("payoutMethods")
	const banks = await getTranslations("banks")

	const kind = primaryMethodOf(account)
	const bank = account.iban ? bankFromIban(account.iban) : null
	const handle = account.payPalHandle ?? account.satispayHandle

	return (
		<div className="flex flex-col gap-3 border-b border-paper-300 p-4 last:border-b-0">
			<div className="grid items-center gap-5 lg:grid-cols-[1fr_150px_160px]">
				<div className="min-w-0">
					<div className="flex flex-wrap items-center gap-2">
						<span className="text-base font-bold">
							{account.displayName}
						</span>
						<span className="rounded-full border-2 border-ink bg-paper-200 px-2 py-px text-[9px] font-bold">
							{kind
								? t(`kind.${kind}`).toUpperCase()
								: "—"}
						</span>
						{account.isDefault ? (
							<span className="rounded-full border-2 border-ink bg-honey px-2 py-px text-[9px] font-bold">
								★ {t("default").toUpperCase()}
							</span>
						) : null}
					</div>

					{account.iban ? (
						<>
							<div className="mt-1 text-xs text-ink-700">
								{bank?.name ?? account.displayName} ·{" "}
								{account.holderName}
							</div>
							<div className="mt-1 truncate font-mono text-[11px] text-ink-600">
								{formatIban(account.iban)}
							</div>
						</>
					) : (
						<>
							<div className="mt-1 text-xs text-ink-700">
								{account.holderName ?? "—"}
							</div>
							<div className="mt-1 truncate font-mono text-[11px] text-ink-600">
								{handle ?? "—"}
							</div>
						</>
					)}

					<div className="mt-1.5 text-[11px] text-ink-600">
						{account.supportsSepaQr
							? t("qrReady")
							: account.iban
								? t("qrUnavailable")
								: t("linkOnly")}
					</div>
				</div>

				{account.isDefault ? (
					<span className="rounded-full border-2 border-ink bg-honey px-2.5 py-2 text-center text-[10px] font-bold">
						★ {t("default").toUpperCase()}
					</span>
				) : (
					<form action={setDefaultPayoutMethodAction}>
						<input
							type="hidden"
							name="id"
							value={account.id}
						/>
						<Button
							type="submit"
							variant="outline"
							size="sm"
							className="w-full"
						>
							{t("makeDefault")}
						</Button>
					</form>
				)}

				<div className="flex gap-2">
					<ButtonLink
						href={`/payments?account=${account.id}`}
						variant="share"
						size="sm"
						className="flex-1"
					>
						{t("requestPayment")} →
					</ButtonLink>
					<form action={deletePayoutMethodAction}>
						<input
							type="hidden"
							name="id"
							value={account.id}
						/>
						<Button
							type="submit"
							variant="ghost"
							size="sm"
							aria-label={t("remove")}
							title={t("remove")}
						>
							✕
						</Button>
					</form>
				</div>
			</div>

			<div className="flex flex-col gap-2 rounded-[14px] border-2 border-dashed border-paper-400 bg-paper-200 p-3">
				<div className="flex flex-wrap items-center justify-between gap-2">
					<span className="micro-label">
						{t("sourcesForAccount")}
					</span>
					<ButtonLink
						href={`/banks?account=${account.id}`}
						variant="outline"
						size="xs"
					>
						+ {t("addSource")}
					</ButtonLink>
				</div>

				{sources.length === 0 ? (
					<p className="text-[11px] text-ink-600">
						{t("noSources")}
					</p>
				) : (
					<div className="flex flex-wrap gap-2">
						{sources.map((source) => (
							<Link
								key={source.id}
								href={`/banks/${source.id}`}
								className="no-underline"
							>
								<SourceChip
									name={source.displayName}
									state={source.state}
									label={banks(
										`state.${source.state}`,
									)}
								/>
							</Link>
						))}
					</div>
				)}
			</div>
		</div>
	)
}
