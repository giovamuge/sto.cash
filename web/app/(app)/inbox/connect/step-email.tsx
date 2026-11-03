"use client"

import { useActionState, useState } from "react"
import { useTranslations } from "next-intl"

import {
	connectMailboxAction,
	type ConnectState,
} from "@/app/(app)/inbox/connect/actions"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Input } from "@/components/ui/field"
import {
	FORWARDING_KINDS,
	guessForwardingKind,
	type ForwardingKind,
} from "@/lib/mailboxes/forwarding-kind"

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
	const [state, action] = useActionState<ConnectState, FormData>(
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
					placeholder="mario.rossi@gmail.com"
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
							<label
								key={option}
								className="press flex cursor-pointer flex-col rounded-tile border-2 border-ink bg-paper-50 p-3 has-[:checked]:bg-honey has-[:focus-visible]:outline"
							>
								<input
									type="radio"
									name="kind"
									value={option}
									checked={kind === option}
									onChange={() => {
										setKind(option)
										setChosen(true)
									}}
									className="sr-only"
								/>
								<span className="text-sm font-bold">
									{t(`kinds.${option}.name`)}
								</span>
								<span className="text-xs text-ink-700">
									{t(`kinds.${option}.hint`)}
								</span>
							</label>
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
