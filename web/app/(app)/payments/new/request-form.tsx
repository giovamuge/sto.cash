"use client"

import { useActionState, useRef, useState } from "react"
import { useTranslations } from "next-intl"

import { createPaymentAction } from "@/app/(app)/payments/actions"
import { AccountOptions } from "@/app/(app)/payments/new/account-options"
import { PayerContact } from "@/app/(app)/payments/new/payer-contact"
import { SegmentedRadios } from "@/app/(app)/payments/new/segmented-radios"
import {
	DueDateField,
	OccurrencesField,
	RepeatField,
	type Repeat,
} from "@/app/(app)/payments/new/when-fields"
import { SubmitButton } from "@/components/submit-button"
import {
	Field,
	fieldErrorId,
	FormError,
	Input,
} from "@/components/ui/field"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { FormState } from "@/lib/form"
import { CURRENCIES, parseAmount } from "@/lib/money"

const DESCRIPTION_MAX = 140
const SYMBOL: Record<string, string> = {
	EUR: "€",
	USD: "$",
	GBP: "£",
}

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
	const [currency, setCurrency] = useState<string>("EUR")
	const [repeat, setRepeat] = useState<Repeat>("once")
	const [dueDate, setDueDate] = useState("")
	const [optionsOpen, setOptionsOpen] = useState(false)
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
			<Field
				label={t("amount")}
				htmlFor="amount"
				error={amountError}
				className="gap-0 [&>label]:sr-only"
			>
				<div className="flex items-center gap-1.5 border-b-2 border-ink pb-1.5 focus-within:border-focus">
					<span
						aria-hidden="true"
						className="text-display-lg font-bold"
					>
						{SYMBOL[currency] ?? currency}
					</span>
					<input
						ref={amountRef}
						id="amount"
						name="amount"
						value={amount}
						onChange={(event) =>
							setAmount(event.target.value)
						}
						aria-invalid={amountError ? true : undefined}
						aria-describedby={
							amountError
								? fieldErrorId("amount")
								: undefined
						}
						// Not type="number": it refuses the comma an Italian
						// keyboard produces. The action parses both.
						type="text"
						inputMode="decimal"
						placeholder={t("amountPlaceholder")}
						autoComplete="off"
						autoFocus
						className="min-w-0 flex-1 border-0 bg-transparent p-0 text-display-2xl font-bold tracking-display outline-none placeholder:text-paper-600"
					/>
				</div>
			</Field>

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

			<button
				type="button"
				aria-expanded={optionsOpen}
				aria-controls="more-options"
				onClick={() => setOptionsOpen(!optionsOpen)}
				className="self-start text-meta font-bold underline decoration-2 underline-offset-[3px]"
			>
				{optionsOpen ? t("optionsHide") : t("optionsShow")}
			</button>
			{/* Kept mounted while folded, so what was typed is still sent. */}
			<div
				id="more-options"
				className={
					optionsOpen ? "flex flex-col gap-4.5" : "hidden"
				}
			>
				<SegmentedRadios
					name="currency"
					legend={t("currency")}
					options={CURRENCIES.map((code) => ({
						value: code,
						label: code,
					}))}
					value={currency as (typeof CURRENCIES)[number]}
					onChange={setCurrency}
				/>
				{recurring ? null : (
					<DueDateField
						recurring={false}
						dueDate={dueDate}
						onDueDateChange={setDueDate}
					/>
				)}
				<PayerContact hasDueDate={dueDate !== ""} />
				<Field
					label={t("expectedIban")}
					hint={t("expectedIbanHint")}
					htmlFor="expectedPayerIban"
					optional={common("optional")}
				>
					<Input
						id="expectedPayerIban"
						name="expectedPayerIban"
						placeholder={t("expectedIbanPlaceholder")}
						className="font-mono uppercase"
						autoComplete="off"
						spellCheck={false}
					/>
				</Field>
			</div>

			<FormError messageKey={state.error} />

			<SubmitButton size="lg" className="w-full">
				{recurring ? t("createRecurring") : t("create")}
			</SubmitButton>
		</form>
	)
}
