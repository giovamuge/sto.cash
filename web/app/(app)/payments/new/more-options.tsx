import { useState } from "react"
import { useTranslations } from "next-intl"

import { PayerContact } from "@/app/(app)/payments/new/payer-contact"
import { SegmentedRadios } from "@/app/(app)/payments/new/segmented-radios"
import { DueDateField } from "@/app/(app)/payments/new/when-fields"
import { Field, Input } from "@/components/ui/field"
import { CURRENCIES, type CurrencyCode } from "@/lib/money"

/** The quiet fold: currency, due date, the payer's email and IBAN. */
export function MoreOptions({
	currency,
	onCurrencyChange,
	recurring,
	dueDate,
	onDueDateChange,
}: {
	currency: CurrencyCode
	onCurrencyChange: (value: CurrencyCode) => void
	recurring: boolean
	dueDate: string
	onDueDateChange: (value: string) => void
}) {
	const t = useTranslations("request")
	const common = useTranslations("common")
	const [open, setOpen] = useState(false)

	return (
		<>
			<button
				type="button"
				aria-expanded={open}
				aria-controls="more-options"
				onClick={() => setOpen(!open)}
				className="self-start text-meta font-bold underline decoration-2 underline-offset-[3px]"
			>
				{open ? t("optionsHide") : t("optionsShow")}
			</button>
			{/* Kept mounted while folded, so what was typed is still sent. */}
			<div
				id="more-options"
				className={open ? "flex flex-col gap-4.5" : "hidden"}
			>
				<SegmentedRadios
					name="currency"
					legend={t("currency")}
					options={CURRENCIES.map((code) => ({
						value: code,
						label: code,
					}))}
					value={currency}
					onChange={onCurrencyChange}
				/>
				{recurring ? null : (
					<DueDateField
						recurring={false}
						dueDate={dueDate}
						onDueDateChange={onDueDateChange}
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
		</>
	)
}
