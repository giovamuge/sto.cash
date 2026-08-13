"use client"

import { useActionState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import { createPaymentAction } from "@/app/(app)/payments/actions"
import { PayoutChoice } from "@/app/(app)/payments/new/payout-choice"
import type { ActionState } from "@/app/(app)/payments/actions"
import { Button } from "@/components/ui/button"
import {
	Field,
	FormError,
	Input,
	Select,
} from "@/components/ui/field"
import type { PayoutAccount } from "@/lib/api/payouts"

const CURRENCIES = ["EUR", "USD", "GBP", "CHF"]

export function PaymentForm({
	accounts,
}: {
	accounts: readonly PayoutAccount[]
}) {
	const t = useTranslations("payments")
	const common = useTranslations("common")
	const [state, action] = useActionState<ActionState, FormData>(
		createPaymentAction,
		{},
	)

	return (
		<form action={action} className="space-y-4">
			<div className="grid gap-4 sm:grid-cols-[2fr_1fr]">
				<Field label={t("amount")} htmlFor="amount">
					<Input
						id="amount"
						name="amount"
						// Not type="number": it refuses the comma an Italian
						// keyboard produces, so a correct amount reads as
						// invalid. The action parses both separators instead.
						type="text"
						inputMode="decimal"
						placeholder="42,50"
						autoComplete="off"
						required
					/>
				</Field>

				<Field label={t("currency")} htmlFor="currency">
					<Select
						id="currency"
						name="currency"
						defaultValue="EUR"
					>
						{CURRENCIES.map((currency) => (
							<option key={currency} value={currency}>
								{currency}
							</option>
						))}
					</Select>
				</Field>
			</div>

			<Field
				label={t("expectedIban")}
				hint={t("expectedIbanHint")}
				htmlFor="expectedPayerIban"
				optional={common("optional")}
			>
				<Input
					id="expectedPayerIban"
					name="expectedPayerIban"
					className="font-token"
					autoComplete="off"
					spellCheck={false}
				/>
			</Field>

			<PayoutChoice accounts={accounts} />

			<FormError
				message={state.error ? t(state.error) : undefined}
			/>
			<Submit label={t("create")} />
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button type="submit" className="w-full" disabled={pending}>
			{label}
		</Button>
	)
}
