"use client"

import { useActionState, useRef, useState } from "react"
import { useTranslations } from "next-intl"

import {
	createPaymentAction,
	type ActionState,
} from "@/app/(app)/payments/actions"
import { AccountPicker } from "@/app/(app)/payments/new/account-picker"
import { PayerContact } from "@/app/(app)/payments/new/payer-contact"
import {
	WhenFields,
	type Repeat,
} from "@/app/(app)/payments/new/when-fields"
import { Button } from "@/components/ui/button"
import { SubmitButton } from "@/components/submit-button"
import {
	Field,
	fieldErrorId,
	FormError,
	Input,
	Select,
} from "@/components/ui/field"
import { pillClasses } from "@/components/ui/pill"
import { Stepper } from "@/components/ui/stepper"
import { cn } from "@/lib/cn"
import type { PayoutAccount } from "@/lib/api/payouts"
import { parseAmount } from "@/lib/money"

const CURRENCIES = ["EUR", "USD", "GBP", "CHF"]
const DESCRIPTION_MAX = 140

/**
 * Two questions, one at a time: how much and what for, then who and where to.
 *
 * Every field lives in one form and the steps only hide each other, so going
 * back never loses what was typed and the whole request is submitted at once.
 * Enter on the first step moves forward instead of submitting half a request.
 * The link itself is shown on the payment's own page, where it survives a
 * refresh — the form ends by going there.
 */
export function RequestWizard({
	accounts,
	defaultAccountId,
}: {
	accounts: readonly PayoutAccount[]
	defaultAccountId?: string
}) {
	const t = useTranslations("request")
	const common = useTranslations("common")
	const [state, action] = useActionState<ActionState, FormData>(
		createPaymentAction,
		{},
	)
	const [step, setStep] = useState(0)
	const [amount, setAmount] = useState("")
	const [currency, setCurrency] = useState("EUR")
	const [description, setDescription] = useState("")
	const [repeat, setRepeat] = useState<Repeat>("once")
	const [dueDate, setDueDate] = useState("")
	const [showErrors, setShowErrors] = useState(false)
	const amountRef = useRef<HTMLInputElement>(null)
	const dueDateRef = useRef<HTMLInputElement>(null)
	const detailsRef = useRef<HTMLInputElement>(null)

	const parsed = parseAmount(amount)
	const amountValid = parsed !== null && parsed > 0
	// A repeating request needs its first date; the step cannot be left
	// without it, since a hidden invalid field would block the submit mutely.
	const dueDateValid = repeat === "once" || dueDate !== ""
	const stepValid = amountValid && dueDateValid
	// "Next" stays enabled: a disabled button cannot say what is missing, so
	// pressing it is what shows the errors, beside the fields that have them.
	const amountError =
		showErrors && !amountValid ? t("errors.amount") : undefined
	const dueDateError =
		showErrors && !dueDateValid
			? t("errors.firstDate")
			: undefined

	function next() {
		if (!stepValid) {
			setShowErrors(true)
			;(amountValid ? dueDateRef : amountRef).current?.focus()
			return
		}
		setStep(1)
		// After the step is revealed, so the field can take focus.
		requestAnimationFrame(() => detailsRef.current?.focus())
	}

	// The control that sent us back is hidden with its step; focus would
	// otherwise fall to the body.
	function back() {
		setStep(0)
		requestAnimationFrame(() => amountRef.current?.focus())
	}

	return (
		<form
			action={action}
			onKeyDown={(event) => {
				if (step === 0 && event.key === "Enter") {
					event.preventDefault()
					next()
				}
			}}
			className="section-shell"
		>
			<Stepper
				steps={[
					t("steps.amount"),
					t("steps.who"),
					t("steps.share"),
				]}
				current={step}
			/>

			<fieldset
				className={cn(
					"flex flex-col gap-5 p-4 sm:p-6",
					step !== 0 && "hidden",
				)}
			>
				<legend className="sr-only">
					{t("steps.amount")}
				</legend>
				<Field
					label={t("amount")}
					htmlFor="amount"
					error={amountError}
				>
					<div className="flex items-stretch gap-2">
						<Input
							ref={amountRef}
							id="amount"
							aria-invalid={
								amountError ? true : undefined
							}
							aria-describedby={
								amountError
									? fieldErrorId("amount")
									: undefined
							}
							name="amount"
							value={amount}
							onChange={(event) =>
								setAmount(event.target.value)
							}
							// Not type="number": it refuses the comma an Italian
							// keyboard produces. The action parses both.
							type="text"
							inputMode="decimal"
							placeholder="0,00"
							autoComplete="off"
							className="h-16 flex-1 font-mono text-display-lg font-extrabold tabular-nums sm:text-display-lg"
							autoFocus
							required
						/>
						<Select
							aria-label={t("currency")}
							name="currency"
							value={currency}
							onChange={(event) =>
								setCurrency(event.target.value)
							}
							className="h-16 w-24"
						>
							{CURRENCIES.map((code) => (
								<option key={code} value={code}>
									{code}
								</option>
							))}
						</Select>
					</div>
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
						value={description}
						onChange={(event) =>
							setDescription(event.target.value)
						}
						maxLength={DESCRIPTION_MAX}
						placeholder={t("descriptionPlaceholder")}
						autoComplete="off"
					/>
				</Field>

				<WhenFields
					repeat={repeat}
					onRepeatChange={setRepeat}
					dueDate={dueDate}
					onDueDateChange={setDueDate}
					dueDateError={dueDateError}
					dueDateRef={dueDateRef}
				/>

				<div className="flex justify-end">
					<Button type="button" onClick={next}>
						{t("next")} →
					</Button>
				</div>
			</fieldset>

			<fieldset
				className={cn(
					"flex flex-col gap-5 p-4 sm:p-6",
					step !== 1 && "hidden",
				)}
			>
				<legend className="sr-only">{t("steps.who")}</legend>
				<button
					type="button"
					onClick={back}
					className={pillClasses({
						className:
							"flex w-fit items-center gap-2 py-1",
					})}
				>
					<span className="font-mono">
						{amountValid ? parsed.toFixed(2) : "—"}{" "}
						{currency}
					</span>
					{description ? (
						<span className="text-ink-700">
							· {description}
						</span>
					) : null}
					{repeat !== "once" ? (
						<span className="text-ink-700">
							· {t(`repeat.${repeat}`)}
						</span>
					) : null}
					<span className="text-ember">{t("change")}</span>
				</button>

				<Field
					label={t("payerName")}
					hint={t("payerNameHint")}
					htmlFor="payerName"
					optional={common("optional")}
				>
					<Input
						ref={detailsRef}
						id="payerName"
						name="payerName"
						placeholder={t("payerNamePlaceholder")}
						autoComplete="off"
					/>
				</Field>

				<PayerContact hasDueDate={dueDate !== ""} />

				<AccountPicker
					accounts={accounts}
					defaultAccountId={defaultAccountId}
				/>

				<details className="rounded-tile border-2 border-dashed border-paper-400 bg-paper-100 p-3">
					<summary className="cursor-pointer text-xs font-bold text-ink-700">
						{t("advanced")}
					</summary>
					<Field
						label={t("expectedIban")}
						hint={t("expectedIbanHint")}
						htmlFor="expectedPayerIban"
						optional={common("optional")}
						className="mt-3"
					>
						<Input
							id="expectedPayerIban"
							name="expectedPayerIban"
							placeholder="IT60X0542811101000000123456"
							className="bg-paper-50 font-token uppercase"
							autoComplete="off"
							spellCheck={false}
						/>
					</Field>
				</details>

				<FormError messageKey={state.error} />

				<div className="flex justify-between gap-2">
					<Button
						type="button"
						variant="ghost"
						onClick={back}
					>
						← {common("back")}
					</Button>
					<SubmitButton>
						{repeat === "once"
							? t("create")
							: t("createRecurring")}{" "}
						→
					</SubmitButton>
				</div>
			</fieldset>
		</form>
	)
}
