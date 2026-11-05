"use client"

import { useActionState, useState } from "react"
import { useTranslations } from "next-intl"

import { connectMailboxAction } from "@/app/(app)/inbox/connect/actions"
import type { FormState } from "@/lib/form"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Input } from "@/components/ui/field"
import {
	FORWARDING_KINDS,
	guessForwardingKind,
	type ForwardingKind,
} from "@/lib/mailboxes/forwarding-kind"
import { ChoiceCard } from "@/components/ui/choice-card"

/**
 * The email whose notifications should reach sto.cash. The kind of mail is
 * guessed from the address as it is typed — it decides which guide follows —
 * and stays the owner's to correct, since a company domain can be Gmail or
 * Outlook underneath. A choice made by hand is not overwritten by the guess.
 */
export function StepEmail({
	account,
	selfHosted,
}: {
	account?: string
	selfHosted: boolean
}) {
	const t = useTranslations("connect.email")
	const [state, action] = useActionState<FormState, FormData>(
		connectMailboxAction,
		{},
	)
	const [kind, setKind] = useState<ForwardingKind>("Gmail")
	const [chosen, setChosen] = useState(false)

	return (
		<form
			action={action}
			className="flex flex-col gap-5 p-4 sm:p-6"
		>
			{account ? (
				<input type="hidden" name="account" value={account} />
			) : null}

			<Field
				label={t("address")}
				hint={t("addressHint")}
				htmlFor="address"
			>
				<Input
					id="address"
					name="address"
					type="email"
					placeholder={t("addressPlaceholder")}
					autoComplete="email"
					autoFocus
					required
					onChange={(event) => {
						if (!chosen) {
							setKind(
								guessForwardingKind(
									event.target.value,
								),
							)
						}
					}}
				/>
			</Field>

			{selfHosted ? (
				<input type="hidden" name="kind" value="Other" />
			) : (
				<fieldset className="flex flex-col gap-2">
					<legend className="micro-label mb-1.5">
						{t("provider")}
					</legend>
					<div className="grid gap-2 sm:grid-cols-2">
						{FORWARDING_KINDS.map((option) => (
							<ChoiceCard
								key={option}
								hideInput
								className="flex-col items-stretch gap-0"
								name="kind"
								value={option}
								checked={kind === option}
								onChange={() => {
									setKind(option)
									setChosen(true)
								}}
							>
								<span className="text-body font-bold">
									{t(`kinds.${option}.name`)}
								</span>
								<span className="text-meta text-ink-700">
									{t(`kinds.${option}.hint`)}
								</span>
							</ChoiceCard>
						))}
					</div>
				</fieldset>
			)}

			<FormError messageKey={state.error} />
			<div className="flex justify-end">
				<SubmitButton>{t("submit")} →</SubmitButton>
			</div>
		</form>
	)
}
