"use client"

import { useActionState, useRef, useState } from "react"
import { useTranslations } from "next-intl"

import { createPaymentAction } from "@/app/(app)/payments/actions"
import { AccountOptions } from "@/app/(app)/payments/new/account-options"
import { AmountField } from "@/app/(app)/payments/new/amount-field"
import { MoreOptions } from "@/app/(app)/payments/new/more-options"
import {
	DueDateField,
	OccurrencesField,
	RepeatField,
	type Repeat,
} from "@/app/(app)/payments/new/when-fields"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Input } from "@/components/ui/field"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { FormState } from "@/lib/form"
import { type CurrencyCode, parseAmount } from "@/lib/money"

const DESCRIPTION_MAX = 140

/**
 * The whole request on one page, as the design draws it: the amount large,
 * who pays, where it should arrive, and a quiet "more options" fold for the
 * currency, a due date, the payer's email and their IBAN.
 *
 * Errors are shown beside the fields once "Crea richiesta" has been pressed,
 * never by disabling the button. The link itself is shown on the payment's own
 * page, where it survives a refresh — the form ends by going there.
 */
export function RequestForm({
	accounts,
	defaultAccountId,
}: {
	accounts: readonly PayoutAccount[]
	defaultAccountId?: string
}) {
	const t = useTranslations("request")
	const common = useTranslations("common")
	const [state, action] = useActionState<FormState, FormData>(
		createPaymentAction,
		{},
	)
	const [amount, setAmount] = useState("")
	const [currency, setCurrency] = useState<CurrencyCode>("EUR")
	const [repeat, setRepeat] = useState<Repeat>("once")
	const [dueDate, setDueDate] = useState("")
	const [showErrors, setShowErrors] = useState(false)
	const amountRef = useRef<HTMLInputElement>(null)
	const dueDateRef = useRef<HTMLInputElement>(null)

	const parsed = parseAmount(amount)
	const amountValid = parsed !== null && parsed > 0
	const recurring = repeat !== "once"
	// A repeating request needs its first date.
	const dueDateValid = !recurring || dueDate !== ""
	const amountError =
		showErrors && !amountValid ? t("errors.amount") : undefined
	const dueDateError =
		showErrors && !dueDateValid
			? t("errors.firstDate")
			: undefined

	function submit(event: React.FormEvent<HTMLFormElement>) {
		if (amountValid && dueDateValid) {
			return
		}
		event.preventDefault()
		setShowErrors(true)
		;(amountValid ? dueDateRef : amountRef).current?.focus()
	}

	return (
		<form
			action={action}
			onSubmit={submit}
			noValidate
			className="section-shell flex w-full flex-col gap-4.5 p-5.5"
		>
			<h2 className="sr-only">{t("title")}</h2>
			<AmountField
				amount={amount}
				onAmountChange={setAmount}
				currency={currency}
				error={amountError}
				inputRef={amountRef}
			/>

			<Field label={t("payerName")} htmlFor="payerName">
				<Input
					id="payerName"
					name="payerName"
					placeholder={t("payerNamePlaceholder")}
					autoComplete="off"
				/>
			</Field>

			<Field
				label={t("description")}
				hint={t("descriptionHint")}
				htmlFor="description"
				optional={common("optional")}
			>
				<Input
					id="description"
					name="description"
					maxLength={DESCRIPTION_MAX}
					placeholder={t("descriptionPlaceholder")}
					autoComplete="off"
				/>
			</Field>

			<AccountOptions
				accounts={accounts}
				defaultAccountId={defaultAccountId}
			/>

			<RepeatField repeat={repeat} onRepeatChange={setRepeat} />
			{recurring ? (
				<div className="grid gap-4 sm:grid-cols-2">
					<DueDateField
						recurring
						dueDate={dueDate}
						onDueDateChange={setDueDate}
						error={dueDateError}
						inputRef={dueDateRef}
					/>
					<OccurrencesField />
				</div>
			) : null}

			<MoreOptions
				currency={currency}
				onCurrencyChange={setCurrency}
				recurring={recurring}
				dueDate={dueDate}
				onDueDateChange={setDueDate}
			/>

			<FormError messageKey={state.error} />

			<SubmitButton size="lg" className="w-full">
				{recurring ? t("createRecurring") : t("create")}
			</SubmitButton>
		</form>
	)
}
