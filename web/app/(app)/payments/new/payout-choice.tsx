"use client"

import { useTranslations } from "next-intl"

import { Field, Select } from "@/components/ui/field"
import type { PayoutAccount } from "@/lib/api/payouts"
import { methodsOf } from "@/lib/payouts/method"

/**
 * Which of the configured payout methods this payment offers.
 *
 * A payment carries exactly one payout account, so this is a choice between
 * accounts rather than a set of checkboxes over methods. With the typed cards
 * on /payout-methods each account is one method, which makes the two read the
 * same in practice — picking "PayPal" here picks the account that is the PayPal
 * method. Offering several methods on a *single* payment would need the API to
 * hold more than one account per payment, which it does not today.
 *
 * The default account is preselected, so the common case is to not touch this.
 */
export function PayoutChoice({
	accounts,
}: {
	accounts: readonly PayoutAccount[]
}) {
	const t = useTranslations("payments")
	const methods = useTranslations("payoutMethods")

	if (accounts.length === 0) {
		return (
			<p className="border-2 border-black bg-orange-200 px-3 py-2 text-sm font-semibold">
				{t("noMethods")}
			</p>
		)
	}

	// accounts[0] is present: the empty case returned above.
	const preselected =
		accounts.find((account) => account.isDefault) ?? accounts[0]!

	return (
		<Field
			label={t("methods")}
			hint={t("methodsHint")}
			htmlFor="payoutAccountId"
		>
			<Select
				id="payoutAccountId"
				name="payoutAccountId"
				defaultValue={preselected.id}
			>
				{accounts.map((account) => (
					<option key={account.id} value={account.id}>
						{account.displayName} ·{" "}
						{methodsOf(account)
							.map((kind) => methods(`kind.${kind}`))
							.join(", ")}
					</option>
				))}
			</Select>
		</Field>
	)
}
