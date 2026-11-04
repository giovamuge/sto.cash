"use client"

import { useTranslations } from "next-intl"

import {
	WhenFields,
	type Repeat,
} from "@/app/(app)/payments/new/when-fields"
import { StepPanel } from "@/components/wizard"
import { Button } from "@/components/ui/button"
import {
	Field,
	fieldErrorId,
	Input,
	Select,
} from "@/components/ui/field"

const CURRENCIES = ["EUR", "USD", "GBP", "CHF"]
const DESCRIPTION_MAX = 140

/**
 * First step: how much, what for, and when. Its errors are shown beside the
 * fields once "Next" has been pressed, never by disabling the button.
 */
export function AmountStep({
	step,
	amount,
	onAmountChange,
	amountError,
	amountRef,
	currency,
	onCurrencyChange,
	description,
	onDescriptionChange,
	repeat,
	onRepeatChange,
	dueDate,
	onDueDateChange,
	dueDateError,
	dueDateRef,
	onNext,
}: {
	step: number
	amount: string
	onAmountChange: (value: string) => void
	amountError: string | undefined
	amountRef: React.Ref<HTMLInputElement>
	currency: string
	onCurrencyChange: (value: string) => void
	description: string
	onDescriptionChange: (value: string) => void
	repeat: Repeat
	onRepeatChange: (value: Repeat) => void
	dueDate: string
	onDueDateChange: (value: string) => void
	dueDateError: string | undefined
	dueDateRef: React.Ref<HTMLInputElement>
	onNext: () => void
}) {
	const t = useTranslations("request")
	const common = useTranslations("common")

	return (
		<StepPanel
			step={step}
			index={0}
			as="fieldset"
			className="gap-5"
		>
			<legend className="sr-only">{t("steps.amount")}</legend>
			<Field
				label={t("amount")}
				htmlFor="amount"
				error={amountError}
			>
				<div className="flex items-stretch gap-2">
					<Input
						ref={amountRef}
						id="amount"
						aria-invalid={amountError ? true : undefined}
						aria-describedby={
							amountError
								? fieldErrorId("amount")
								: undefined
						}
						name="amount"
						value={amount}
						onChange={(event) =>
							onAmountChange(event.target.value)
						}
						// Not type="number": it refuses the comma an Italian
						// keyboard produces. The action parses both.
						type="text"
						inputMode="decimal"
						placeholder={t("amountPlaceholder")}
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
							onCurrencyChange(event.target.value)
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
						onDescriptionChange(event.target.value)
					}
					maxLength={DESCRIPTION_MAX}
					placeholder={t("descriptionPlaceholder")}
					autoComplete="off"
				/>
			</Field>

			<WhenFields
				repeat={repeat}
				onRepeatChange={onRepeatChange}
				dueDate={dueDate}
				onDueDateChange={onDueDateChange}
				dueDateError={dueDateError}
				dueDateRef={dueDateRef}
			/>

			<div className="flex justify-end">
				<Button type="button" onClick={onNext}>
					{t("next")} →
				</Button>
			</div>
		</StepPanel>
	)
}
