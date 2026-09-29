"use client"

import { useTranslations } from "next-intl"

import { Field, Input } from "@/components/ui/field"
import {
	bankFromIban,
	formatIban,
	isValidIban,
	looksLikeIban,
	normalizeIban,
} from "@/lib/banks/from-iban"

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
	onIbanChange,
	initialHolder,
	initialBic,
}: {
	iban: string
	onIbanChange: (value: string) => void
	initialHolder: string
	initialBic: string
}) {
	const t = useTranslations("payoutMethods")
	const common = useTranslations("common")
	const { complete, valid, bank } = checkIban(iban)

	return (
		<>
			<Field label={t("iban")} htmlFor="iban">
				<Input
					id="iban"
					name="iban"
					value={formatIban(iban)}
					onChange={(event) =>
						onIbanChange(event.target.value)
					}
					placeholder="IT60 X054 2811 1010 0000 0123 456"
					className="font-token text-[15px] uppercase"
					inputMode="text"
					autoComplete="off"
					autoCapitalize="characters"
					spellCheck={false}
					aria-invalid={complete && !valid}
					aria-describedby="iban-status"
					autoFocus
					required
				/>
				<p
					id="iban-status"
					aria-live="polite"
					className="min-h-4 text-[11px] font-bold"
				>
					{valid ? (
						<span className="text-moss">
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

			<Field label={t("holderName")} htmlFor="holderName">
				<Input
					id="holderName"
					name="holderName"
					defaultValue={initialHolder}
					placeholder="Mario Rossi"
					autoComplete="name"
					required
				/>
			</Field>

			<input
				type="hidden"
				name="bankName"
				value={bank?.name ?? ""}
			/>

			<details className="text-[11px]">
				<summary className="w-fit cursor-pointer font-bold text-ink-700">
					{t("bicToggle")}
				</summary>
				<Field
					label={t("bic")}
					htmlFor="bic"
					optional={common("optional")}
					className="mt-2"
				>
					<Input
						id="bic"
						name="bic"
						defaultValue={initialBic}
						placeholder="BPMOIT22XXX"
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
	const valid = complete && isValidIban(normalized)

	return {
		complete,
		valid,
		bank: valid ? bankFromIban(normalized) : null,
	}
}
