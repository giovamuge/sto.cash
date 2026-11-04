"use client"

import { useTranslations } from "next-intl"

import { AccountPicker } from "@/app/(app)/payments/new/account-picker"
import { PayerContact } from "@/app/(app)/payments/new/payer-contact"
import type { Repeat } from "@/app/(app)/payments/new/when-fields"
import { StepPanel } from "@/components/wizard"
import { Button } from "@/components/ui/button"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Input } from "@/components/ui/field"
import { NoteBox } from "@/components/ui/section-parts"
import { pillClasses } from "@/components/ui/pill"
import type { PayoutAccount } from "@/lib/api/payouts"

/**
 * Second step: who is asked, and where the money should arrive. It opens with
 * a summary of the first step that doubles as the way back to it.
 */
export function WhoStep({
	step,
	summary,
	hasDueDate,
	accounts,
	defaultAccountId,
	detailsRef,
	error,
	onBack,
}: {
	step: number
	/** The first step's answers, as the button back to it reads them. */
	summary: {
		amount: string
		currency: string
		description: string
		repeat: Repeat
	}
	hasDueDate: boolean
	accounts: readonly PayoutAccount[]
	defaultAccountId?: string
	detailsRef: React.Ref<HTMLInputElement>
	error?: string
	onBack: () => void
}) {
	const t = useTranslations("request")
	const common = useTranslations("common")

	return (
		<StepPanel
			step={step}
			index={1}
			as="fieldset"
			className="gap-5"
		>
			<legend className="sr-only">{t("steps.who")}</legend>
			<button
				type="button"
				onClick={onBack}
				className={pillClasses({
					className: "flex w-fit items-center gap-2 py-1",
				})}
			>
				<span className="font-mono">
					{summary.amount} {summary.currency}
				</span>
				{summary.description ? (
					<span className="text-ink-700">
						· {summary.description}
					</span>
				) : null}
				{summary.repeat !== "once" ? (
					<span className="text-ink-700">
						· {t(`repeat.${summary.repeat}`)}
					</span>
				) : null}
				{/* Ember on the pill's honey hover is 3.1:1; ink, underlined, is not. */}
				<span className="font-bold underline decoration-2 underline-offset-2">
					{t("change")}
				</span>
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

			<PayerContact hasDueDate={hasDueDate} />

			<AccountPicker
				accounts={accounts}
				defaultAccountId={defaultAccountId}
			/>

			<NoteBox as="details">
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
						placeholder={t("expectedIbanPlaceholder")}
						className="bg-paper-50 font-token uppercase"
						autoComplete="off"
						spellCheck={false}
					/>
				</Field>
			</NoteBox>

			<FormError messageKey={error} />

			<div className="flex justify-between gap-2">
				<Button
					type="button"
					variant="ghost"
					onClick={onBack}
				>
					← {common("back")}
				</Button>
				<SubmitButton>
					{summary.repeat === "once"
						? t("create")
						: t("createRecurring")}{" "}
					→
				</SubmitButton>
			</div>
		</StepPanel>
	)
}
