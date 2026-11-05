"use client"

import { useId } from "react"
import { useTranslations } from "next-intl"

import { Field, Input } from "@/components/ui/field"
import type { IbanBank } from "@/lib/banks/from-iban"
import {
	formatIban,
	isValidIban,
	looksLikeIban,
	normalizeIban,
} from "@/lib/banks/iban"

/**
 * An IBAN checked as it is typed.
 *
 * The verdict waits until the input has the length of a full IBAN: telling
 * someone "invalid" at the third character is noise. From then on it answers
 * immediately — the bank it belongs to when the check digits hold, the
 * specific problem when they do not — so a mistyped digit is caught with the
 * field still in focus rather than after a round trip.
 */
export function IbanField({
	iban,
	bank,
	onIbanChange,
	initialHolder,
	initialBic,
}: {
	iban: string
	/** The bank behind a valid IBAN, once it is known (see useIbanBank). */
	bank: IbanBank | null
	onIbanChange: (value: string) => void
	initialHolder: string
	initialBic: string
}) {
	const t = useTranslations("payoutMethods")
	const common = useTranslations("common")
	const { complete, valid } = checkIban(iban)
	// The field is on a page once per form — an edit form beside the add form
	// would share fixed ids, and a label would point at the wrong input.
	const id = useId()
	const ibanId = `${id}-iban`
	const statusId = `${id}-iban-status`
	const holderId = `${id}-holder`
	const bicId = `${id}-bic`

	return (
		<>
			<Field label={t("iban")} htmlFor={ibanId}>
				<Input
					id={ibanId}
					name="iban"
					value={formatIban(iban)}
					onChange={(event) =>
						onIbanChange(event.target.value)
					}
					placeholder={t("ibanPlaceholder")}
					className="font-token uppercase sm:text-lead"
					inputMode="text"
					autoComplete="off"
					autoCapitalize="characters"
					spellCheck={false}
					aria-invalid={complete && !valid}
					aria-describedby={statusId}
					autoFocus
					required
				/>
				<p
					id={statusId}
					aria-live="polite"
					className="min-h-4 text-meta font-bold"
				>
					{valid ? (
						<span className="text-moss-700">
							✓ {bank ? bank.name : t("ibanValid")}
						</span>
					) : complete ? (
						<span className="text-ember-600">
							{t("ibanWrongDigits")}
						</span>
					) : (
						<span className="font-normal text-ink-600">
							{t("ibanHint")}
						</span>
					)}
				</p>
			</Field>

			<Field label={t("holderName")} htmlFor={holderId}>
				<Input
					id={holderId}
					name="holderName"
					defaultValue={initialHolder}
					placeholder={t("holderPlaceholder")}
					autoComplete="name"
					required
				/>
			</Field>

			<details className="text-meta">
				<summary className="w-fit cursor-pointer font-bold text-ink-700">
					{t("bicToggle")}
				</summary>
				<Field
					label={t("bic")}
					htmlFor={bicId}
					optional={common("optional")}
					className="mt-2"
				>
					<Input
						id={bicId}
						name="bic"
						defaultValue={initialBic}
						placeholder={t("bicPlaceholder")}
						className="font-token uppercase"
						autoComplete="off"
						spellCheck={false}
					/>
				</Field>
			</details>
		</>
	)
}

/** The verdict on a typed IBAN, shared by the field and the form's submit. */
export function checkIban(iban: string) {
	const normalized = normalizeIban(iban)
	const complete = looksLikeIban(normalized)

	return { complete, valid: complete && isValidIban(normalized) }
}
