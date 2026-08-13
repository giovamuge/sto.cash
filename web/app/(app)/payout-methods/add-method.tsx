"use client"

import { useActionState, useState } from "react"
import { useTranslations } from "next-intl"

import {
	createPayoutMethodAction,
	type MethodState,
} from "@/app/(app)/payout-methods/actions"
import { IbanFields } from "@/app/(app)/payout-methods/iban-fields"
import {
	HandleField,
	Submit,
} from "@/app/(app)/payout-methods/handle-field"
import { Button } from "@/components/ui/button"
import { Field, FormError, Input } from "@/components/ui/field"
import {
	PAYOUT_METHOD_KINDS,
	type PayoutMethodKind,
} from "@/lib/payouts/method"

/**
 * Choosing the kind first is what makes the rest of the form small.
 *
 * The old single panel showed every field of every method at once and let the
 * API decide afterwards which combination was legal. Here the choice comes
 * first and the form that follows asks only for what that method needs — three
 * fields for a bank transfer, one for the other two.
 */
export function AddMethod() {
	const t = useTranslations("payoutMethods")
	const common = useTranslations("common")
	const [kind, setKind] = useState<PayoutMethodKind | null>(null)
	const [state, action] = useActionState<MethodState, FormData>(
		createPayoutMethodAction,
		{},
	)

	if (kind === null) {
		return (
			<div className="flex flex-wrap gap-2">
				{PAYOUT_METHOD_KINDS.map((option) => (
					<Button
						key={option}
						type="button"
						variant="outline"
						onClick={() => setKind(option)}
					>
						+ {t(`kind.${option}`)}
					</Button>
				))}
			</div>
		)
	}

	return (
		<form action={action} className="space-y-4">
			<div className="flex items-center justify-between gap-3">
				<h3 className="text-sm font-extrabold uppercase tracking-wide">
					{t(`add.${kind}`)}
				</h3>
				<button
					type="button"
					onClick={() => setKind(null)}
					className="text-sm font-semibold underline underline-offset-2"
				>
					{common("cancel")}
				</button>
			</div>

			{kind === "iban" ? <IbanFields /> : null}
			{kind === "paypal" ? (
				<HandleField
					kind="paypal"
					name="payPalHandle"
					label={t("payPalHandle")}
					hint={t("payPalHandleHint")}
					placeholder="paypal.me/annarossi"
				/>
			) : null}
			{kind === "satispay" ? (
				<HandleField
					kind="satispay"
					name="satispayHandle"
					label={t("satispayHandle")}
					hint={t("satispayHandleHint")}
					placeholder="annarossi"
				/>
			) : null}

			{/* Used only when the bank could not be derived and the user gave
			    no name of their own. */}
			<input
				type="hidden"
				name="defaultName"
				value={t(`kind.${kind}`)}
			/>

			<Field
				label={t("displayName")}
				hint={t("displayNameHint")}
				htmlFor="displayName"
				optional={common("optional")}
			>
				<Input id="displayName" name="displayName" />
			</Field>

			<FormError
				message={
					state.error ? common("genericError") : undefined
				}
			/>
			<Submit label={common("create")} />
		</form>
	)
}
