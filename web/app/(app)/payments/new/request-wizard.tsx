"use client"

import { useActionState, useRef, useState } from "react"
import { useFormatter, useTranslations } from "next-intl"

import { createPaymentAction } from "@/app/(app)/payments/actions"
import { AmountStep } from "@/app/(app)/payments/new/amount-step"
import { WhoStep } from "@/app/(app)/payments/new/who-step"
import type { Repeat } from "@/app/(app)/payments/new/when-fields"
import { Stepper } from "@/components/ui/stepper"
import { useSteps } from "@/components/wizard"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { FormState } from "@/lib/form"
import { parseAmount } from "@/lib/money"
import { formatPlainAmount } from "@/lib/format"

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
	const format = useFormatter()
	const [state, action] = useActionState<FormState, FormData>(
		createPaymentAction,
		{},
	)
	const { step, form, goTo, advanceOnEnter } = useSteps(1)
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
		goTo(1, () => detailsRef.current)
	}

	// The control that sent us back is hidden with its step; focus would
	// otherwise fall to the body.
	function back() {
		goTo(0, () => amountRef.current)
	}

	return (
		<form
			ref={form}
			action={action}
			onKeyDown={(event) => advanceOnEnter(event, next)}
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

			<AmountStep
				step={step}
				amount={amount}
				onAmountChange={setAmount}
				amountError={amountError}
				amountRef={amountRef}
				currency={currency}
				onCurrencyChange={setCurrency}
				description={description}
				onDescriptionChange={setDescription}
				repeat={repeat}
				onRepeatChange={setRepeat}
				dueDate={dueDate}
				onDueDateChange={setDueDate}
				dueDateError={dueDateError}
				dueDateRef={dueDateRef}
				onNext={next}
			/>

			<WhoStep
				step={step}
				summary={{
					amount: amountValid
						? formatPlainAmount(format, parsed)
						: "—",
					currency,
					description,
					repeat,
				}}
				hasDueDate={dueDate !== ""}
				accounts={accounts}
				defaultAccountId={defaultAccountId}
				detailsRef={detailsRef}
				error={state.error}
				onBack={back}
			/>
		</form>
	)
}
