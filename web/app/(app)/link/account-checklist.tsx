"use client"

import { useTranslations } from "next-intl"

import { MethodIcon } from "@/components/ui/method-icon"
import type { PayoutMethodKind } from "@/lib/payouts/method"
import { ChoiceCard } from "@/components/ui/choice-card"

/** An account as the checklist shows it: named, and said in a few words. */
export type ChecklistAccount = {
	id: string
	displayName: string
	kind: PayoutMethodKind
	/** The bank, or the IBAN or handle when the bank is not known. */
	detail: string | null
}

/**
 * Which accounts the page shows. Everything is ticked on a first setup — the
 * common wish is "show how to pay me" — and the owner unticks what does not
 * belong, like a business IBAN on a personal page.
 */
export function AccountChecklist({
	accounts,
	selected,
}: {
	accounts: readonly ChecklistAccount[]
	selected: readonly string[] | null
}) {
	const t = useTranslations("link")

	return (
		<fieldset className="flex flex-col gap-2">
			<legend className="micro-label mb-1.5">
				{t("accounts")}
			</legend>
			{accounts.map((account) => {
				return (
					<ChoiceCard
						key={account.id}
						type="checkbox"
						name="account"
						value={account.id}
						defaultChecked={
							selected === null ||
							selected.includes(account.id)
						}
					>
						<MethodIcon kind={account.kind} size="sm" />
						<span className="min-w-0 flex-1">
							<span className="block truncate text-meta font-bold">
								{account.displayName}
							</span>
							<span className="block truncate text-meta text-ink-700">
								{account.detail}
							</span>
						</span>
					</ChoiceCard>
				)
			})}
		</fieldset>
	)
}
