"use client"

import { useTranslations } from "next-intl"

import { FormGroup } from "@/components/ui/form-rows"
import { MethodIcon } from "@/components/ui/method-icon"
import type { PayoutMethodKind } from "@/lib/payouts/method"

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
		<fieldset>
			<FormGroup title={t("accounts")}>
				{accounts.map((account) => (
					<label
						key={account.id}
						className="flex cursor-pointer items-center gap-3 border-t-1.5 border-paper-300 py-2.5 has-[:focus-visible]:outline has-[:focus-visible]:outline-3 has-[:focus-visible]:outline-offset-2 has-[:focus-visible]:outline-focus"
					>
						<MethodIcon kind={account.kind} size="sm" />
						<span className="min-w-0 flex-1">
							<span className="block truncate text-body font-semibold">
								{account.displayName}
							</span>
							<span className="block truncate text-meta text-ink-600">
								{account.detail}
							</span>
						</span>
						<input
							type="checkbox"
							name="account"
							value={account.id}
							defaultChecked={
								selected === null ||
								selected.includes(account.id)
							}
							className="h-5 w-5 accent-ink"
						/>
					</label>
				))}
			</FormGroup>
		</fieldset>
	)
}
