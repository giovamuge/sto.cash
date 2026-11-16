"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import { enableDetectionAction } from "@/app/(app)/payout-methods/[id]/actions"
import type { FormState } from "@/lib/form"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Select } from "@/components/ui/field"
import { ChoiceCard } from "@/components/ui/choice-card"

type Choice = { id: string; label: string }

/**
 * Turning detection on: which email the bank writes to, and — only when the
 * account does not already say — which bank it is. One press in the common
 * case, where the bank comes from the IBAN and there is a single email.
 */
export function DetectionForm({
	accountId,
	mailboxes,
	banks,
	suggestedBank,
}: {
	accountId: string
	mailboxes: readonly Choice[]
	banks: readonly Choice[]
	suggestedBank?: string
}) {
	const t = useTranslations("account.detection")
	const [state, action] = useActionState<FormState, FormData>(
		enableDetectionAction,
		{},
	)

	return (
		<form action={action} className="flex flex-col gap-4">
			<input type="hidden" name="account" value={accountId} />

			<fieldset className="flex flex-col gap-1.5">
				<legend className="micro-label mb-1.5">
					{t("mailbox")}
				</legend>
				{mailboxes.map((mailbox, index) => (
					<ChoiceCard
						key={mailbox.id}
						className="text-body"
						name="mailbox"
						value={mailbox.id}
						defaultChecked={index === 0}
						required
					>
						<span className="min-w-0 break-all font-bold">
							{mailbox.label}
						</span>
					</ChoiceCard>
				))}
			</fieldset>

			{suggestedBank ? (
				<input
					type="hidden"
					name="bank"
					value={suggestedBank}
				/>
			) : (
				<Field
					label={t("bank")}
					hint={t("bankHint")}
					htmlFor="detection-bank"
				>
					<Select
						id="detection-bank"
						name="bank"
						required
						defaultValue=""
					>
						<option value="" disabled>
							{t("bankPlaceholder")}
						</option>
						{banks.map((bank) => (
							<option key={bank.id} value={bank.id}>
								{bank.label}
							</option>
						))}
					</Select>
				</Field>
			)}

			<FormError messageKey={state.error} />

			<div className="flex justify-end">
				<SubmitButton>{t("enable")} →</SubmitButton>
			</div>
		</form>
	)
}
