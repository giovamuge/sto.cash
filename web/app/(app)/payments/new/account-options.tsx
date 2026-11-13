"use client"

import { useTranslations } from "next-intl"

import {
	AccountTile,
	accountNumber,
} from "@/app/(app)/payments/account-tile"
import type { PayoutAccount } from "@/lib/api/payouts"

/**
 * Where this payment should arrive, as the design's list of radio rows: the
 * account's tile, its name, and its IBAN or handle in mono underneath. With a
 * single account the answer is the only row, already chosen.
 */
export function AccountOptions({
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

	return (
		<fieldset>
			<legend className="micro-label mb-1">
				{t("account")}
			</legend>
			{accounts.map((account) => (
				<label
					key={account.id}
					className="flex cursor-pointer items-center gap-3 border-b-1.5 border-paper-300 py-2.5 has-[:focus-visible]:ring-3 has-[:focus-visible]:ring-focus"
				>
					<input
						type="radio"
						name="payoutAccountId"
						value={account.id}
						defaultChecked={account.id === selected?.id}
						className="peer sr-only"
					/>
					<span
						aria-hidden="true"
						className="flex h-5.5 w-5.5 shrink-0 items-center justify-center rounded-full border-2 border-ink bg-paper-50 peer-checked:bg-ink peer-checked:after:block peer-checked:after:content-[''] peer-checked:after:h-2 peer-checked:after:w-2 peer-checked:after:rounded-full peer-checked:after:bg-paper-50"
					/>
					<AccountTile account={account} />
					<span className="min-w-0 flex-1">
						<span className="block font-semibold">
							{account.displayName}
						</span>
						<span className="block truncate font-mono text-meta text-ink-600">
							{accountNumber(account)}
						</span>
					</span>
				</label>
			))}
		</fieldset>
	)
}
