"use client"

import { useState } from "react"
import { useTranslations } from "next-intl"

import { Field, Input } from "@/components/ui/field"
import { bankFromIban, formatIban } from "@/lib/banks/from-iban"

/**
 * The IBAN identifies its own bank, so there is no bank to search for.
 *
 * The previous form opened with a dropdown of eight institutions, and picking
 * the wrong one — or not finding yours — set the reconciliation filter wrong.
 * Here the first field is the IBAN the user came to type anyway, and the bank
 * name appears underneath it as a consequence. Nothing is gated on recognising
 * it: an unknown code just leaves the name blank and editable, which is the
 * same amount of typing the old dropdown cost when it missed.
 */
export function IbanFields({
	defaultIban = "",
	defaultHolder = "",
	defaultBic = "",
}: {
	defaultIban?: string
	defaultHolder?: string
	defaultBic?: string
}) {
	const t = useTranslations("payoutMethods")
	const common = useTranslations("common")
	const [iban, setIban] = useState(defaultIban)

	const bank = bankFromIban(iban)

	return (
		<div className="space-y-4">
			<Field
				label={t("iban")}
				hint={t("ibanHint")}
				htmlFor="iban"
			>
				<Input
					id="iban"
					name="iban"
					value={formatIban(iban)}
					onChange={(event) => setIban(event.target.value)}
					placeholder="IT60 X054 2811 1010 0000 0123 456"
					autoComplete="off"
					spellCheck={false}
					className="font-token uppercase"
					required
				/>
			</Field>

			{/* Feedback that the IBAN was understood, shown only once it is.
			    Silence while typing is deliberate — an error on every partial
			    IBAN would fire on every keystroke of a correct one. */}
			{bank ? (
				<p className="border-2 border-black bg-golden-bell-100 px-3 py-2 text-sm font-semibold">
					{t("recognised", { bank: bank.name })}
				</p>
			) : null}

			<Field label={t("holderName")} htmlFor="holderName">
				<Input
					id="holderName"
					name="holderName"
					defaultValue={defaultHolder}
					autoComplete="name"
					required
				/>
			</Field>

			{/*
			 * Carried through so the IBAN card can name the bank without
			 * re-deriving it, and so a user who corrects a wrong or missing
			 * name has somewhere to put the correction.
			 */}
			<input
				type="hidden"
				name="bankName"
				value={bank?.name ?? ""}
			/>
			<input
				type="hidden"
				name="senderPattern"
				value={bank?.senderPattern ?? ""}
			/>

			<Field
				label={t("bic")}
				hint={t("bicHint")}
				htmlFor="bic"
				optional={common("optional")}
			>
				<Input
					id="bic"
					name="bic"
					defaultValue={defaultBic}
					placeholder="UNCRITMM"
					autoComplete="off"
					spellCheck={false}
					className="font-token uppercase"
				/>
			</Field>
		</div>
	)
}
