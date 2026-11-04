"use client"

import { useTranslations } from "next-intl"

import { MethodIcon } from "@/components/ui/method-icon"
import type { PayoutAccount } from "@/lib/api/payouts"
import { primaryMethodOf } from "@/lib/payouts/method"
import { ChoiceCard } from "@/components/ui/choice-card"

/**
 * Where this payment should arrive. Asked only when there is a choice to
 * make: with one account the question has one answer, so it is submitted
 * silently instead of shown.
 */
export function AccountPicker({
	accounts,
	defaultAccountId,
}: {
	accounts: readonly PayoutAccount[]
	defaultAccountId?: string
}) {
	const t = useTranslations("request")
	const fallback =
		accounts.find((account) => account.isDefault) ?? accounts[0]
	const selected =
		accounts.find((account) => account.id === defaultAccountId) ??
		fallback

	if (accounts.length <= 1) {
		return selected ? (
			<input
				type="hidden"
				name="payoutAccountId"
				value={selected.id}
			/>
		) : null
	}

	return (
		<fieldset className="flex flex-col gap-1.5">
			<legend className="micro-label mb-1.5">
				{t("account")}
			</legend>
			<div className="grid gap-2 sm:grid-cols-2">
				{accounts.map((account) => (
					<ChoiceCard
						key={account.id}
						hideInput
						name="payoutAccountId"
						value={account.id}
						defaultChecked={account.id === selected?.id}
					>
						<MethodIcon
							kind={primaryMethodOf(account) ?? "iban"}
							size="sm"
						/>
						<span className="min-w-0 flex-1 truncate text-xs font-bold">
							{account.displayName}
						</span>
					</ChoiceCard>
				))}
			</div>
		</fieldset>
	)
}
