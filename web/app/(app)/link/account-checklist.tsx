"use client"

import { useTranslations } from "next-intl"

import { MethodIcon } from "@/components/ui/method-icon"
import type { PayoutAccount } from "@/lib/api/payouts"
import { bankFromIban, formatIban } from "@/lib/banks/from-iban"
import { handleOf, primaryMethodOf } from "@/lib/payouts/method"

/**
 * Which accounts the page shows. Everything is ticked on a first setup — the
 * common wish is "show how to pay me" — and the owner unticks what does not
 * belong, like a business IBAN on a personal page.
 */
export function AccountChecklist({
	accounts,
	selected,
}: {
	accounts: readonly PayoutAccount[]
	selected: readonly string[] | null
}) {
	const t = useTranslations("link")

	return (
		<fieldset className="flex flex-col gap-2">
			<legend className="micro-label mb-1.5">
				{t("accounts")}
			</legend>
			{accounts.map((account) => {
				const kind = primaryMethodOf(account) ?? "iban"
				const detail = account.iban
					? (bankFromIban(account.iban)?.name ??
						formatIban(account.iban))
					: handleOf(account)

				return (
					<label
						key={account.id}
						className="press flex cursor-pointer items-center gap-3 rounded-[14px] border-2 border-ink bg-paper-50 p-3 has-[:checked]:bg-honey"
					>
						<input
							type="checkbox"
							name="account"
							value={account.id}
							defaultChecked={
								selected === null ||
								selected.includes(account.id)
							}
							className="h-4 w-4 accent-ink"
						/>
						<MethodIcon kind={kind} size="sm" />
						<span className="min-w-0 flex-1">
							<span className="block truncate text-xs font-bold">
								{account.displayName}
							</span>
							<span className="block truncate text-[11px] text-ink-700">
								{detail}
							</span>
						</span>
					</label>
				)
			})}
		</fieldset>
	)
}
