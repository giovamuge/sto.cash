"use client"

import { useActionState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	createPayoutAccountAction,
	type PayoutState,
} from "@/app/(app)/settings/payout-actions"
import { Button } from "@/components/ui/button"
import { Field, FormError, Input } from "@/components/ui/field"

export function PayoutAccountForm() {
	const t = useTranslations("payouts")
	const common = useTranslations("common")
	const [state, action] = useActionState<PayoutState, FormData>(
		createPayoutAccountAction,
		{},
	)

	return (
		<form
			action={action}
			className="space-y-4 border-t-2 border-black pt-4"
		>
			<Field label={t("displayName")} htmlFor="payout-name">
				<Input
					id="payout-name"
					name="displayName"
					placeholder={t("displayNamePlaceholder")}
					required
				/>
			</Field>

			<div className="grid gap-4 sm:grid-cols-2">
				<Field
					label={t("iban")}
					hint={t("ibanHint")}
					htmlFor="payout-iban"
					optional={common("optional")}
				>
					<Input
						id="payout-iban"
						name="iban"
						className="font-token"
						spellCheck={false}
						autoComplete="off"
					/>
				</Field>

				<Field
					label={t("holderName")}
					hint={t("holderNameHint")}
					htmlFor="payout-holder"
					optional={common("optional")}
				>
					<Input id="payout-holder" name="holderName" />
				</Field>
			</div>

			<div className="grid gap-4 sm:grid-cols-3">
				<Field
					label="PayPal"
					htmlFor="payout-paypal"
					optional={common("optional")}
				>
					<Input
						id="payout-paypal"
						name="payPalHandle"
						placeholder="paypal.me/…"
						spellCheck={false}
					/>
				</Field>
				<Field
					label="Satispay"
					htmlFor="payout-satispay"
					optional={common("optional")}
				>
					<Input
						id="payout-satispay"
						name="satispayHandle"
						spellCheck={false}
					/>
				</Field>
				<Field
					label="BIC"
					htmlFor="payout-bic"
					optional={common("optional")}
				>
					<Input
						id="payout-bic"
						name="bic"
						className="font-token"
						spellCheck={false}
					/>
				</Field>
			</div>

			<FormError
				message={state.error ? t("invalid") : undefined}
			/>
			<Submit label={t("add")} />
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button type="submit" variant="outline" disabled={pending}>
			{label}
		</Button>
	)
}
