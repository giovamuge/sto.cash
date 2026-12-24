"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import { connectBankAction } from "@/app/(app)/payout-methods/[id]/bank-actions"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Select } from "@/components/ui/field"
import type { FormState } from "@/lib/form"

/** Which bank holds the account; the rest happens on the bank's own screen. */
export function BankFeedForm({
	accountId,
	country,
	banks,
}: {
	accountId: string
	country: string
	banks: readonly string[]
}) {
	const t = useTranslations("account.bankFeed")
	const [state, action] = useActionState<FormState, FormData>(
		connectBankAction,
		{},
	)

	return (
		<form action={action} className="flex flex-col gap-4">
			<input type="hidden" name="account" value={accountId} />
			<input type="hidden" name="country" value={country} />
			<Field label={t("bank")} htmlFor="bank-feed-bank">
				<Select
					id="bank-feed-bank"
					name="institution"
					required
					defaultValue=""
				>
					<option value="" disabled>
						{t("bankPlaceholder")}
					</option>
					{banks.map((bank) => (
						<option key={bank} value={bank}>
							{bank}
						</option>
					))}
				</Select>
			</Field>
			<FormError messageKey={state.error} />
			<div className="flex justify-end">
				<SubmitButton>{t("connect")} →</SubmitButton>
			</div>
		</form>
	)
}
