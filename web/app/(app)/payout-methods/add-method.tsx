"use client"

import { useActionState, useState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	createPayoutMethodAction,
	type MethodState,
} from "@/app/(app)/payout-methods/actions"
import { Button } from "@/components/ui/button"
import { Field, FormError, Input } from "@/components/ui/field"
import { SegmentedControl } from "@/components/ui/segmented"
import { bankFromIban, formatIban } from "@/lib/banks/from-iban"
import {
	PAYOUT_METHOD_KINDS,
	type PayoutMethodKind,
} from "@/lib/payouts/method"

const HANDLE_PLACEHOLDER: Record<PayoutMethodKind, string> = {
	iban: "",
	paypal: "paypal.me/mrossi",
	satispay: "@mrossi",
}

/**
 * Choosing the kind first is what keeps the rest of the form small.
 *
 * The alternative — every field of every method on screen at once, most of them
 * blank — was the experience being replaced here. The kind is a segmented
 * control rather than a dropdown because picking it changes which fields exist,
 * and a choice with consequences that large should stay visible while it is
 * made.
 */
export function AddMethod() {
	const t = useTranslations("payoutMethods")
	const common = useTranslations("common")
	const [kind, setKind] = useState<PayoutMethodKind>("iban")
	const [iban, setIban] = useState("")
	const [state, action] = useActionState<MethodState, FormData>(
		createPayoutMethodAction,
		{},
	)

	const bank = kind === "iban" ? bankFromIban(iban) : null

	return (
		<form
			action={action}
			className="flex flex-col gap-3.5 px-4 py-[18px]"
		>
			<div>
				<span className="micro-label mb-1.5 block">
					{t("type")}
				</span>
				<SegmentedControl
					value={kind}
					onChange={setKind}
					options={PAYOUT_METHOD_KINDS.map((option) => ({
						value: option,
						label: t(`kind.${option}`).toUpperCase(),
					}))}
				/>
			</div>

			<div className="grid gap-3.5 sm:grid-cols-3">
				<Field label={t("displayName")} htmlFor="displayName">
					<Input
						id="displayName"
						name="displayName"
						placeholder={t("displayNamePlaceholder")}
					/>
				</Field>

				{kind === "iban" ? (
					<>
						<Field
							label={t("holderName")}
							htmlFor="holderName"
						>
							<Input
								id="holderName"
								name="holderName"
								placeholder="M. Rossi"
								autoComplete="name"
								required
							/>
						</Field>

						<Field
							label={t("bic")}
							htmlFor="bic"
							optional={common("optional")}
						>
							<Input
								id="bic"
								name="bic"
								placeholder="FEBIITM2XXX"
								className="font-token uppercase"
								autoComplete="off"
								spellCheck={false}
							/>
						</Field>

						<Field
							label={t("iban")}
							htmlFor="iban"
							className="sm:col-span-2"
							hint={
								bank
									? t("recognised", {
											bank: bank.name,
										})
									: t("ibanHint")
							}
						>
							<Input
								id="iban"
								name="iban"
								value={formatIban(iban)}
								onChange={(event) =>
									setIban(event.target.value)
								}
								placeholder="IT60 X054 2811 1010 0000 0123 456"
								className="font-token uppercase"
								autoComplete="off"
								spellCheck={false}
								required
							/>
						</Field>

						{/* Carried through so the card can name the bank
						    without re-deriving it. */}
						<input
							type="hidden"
							name="bankName"
							value={bank?.name ?? ""}
						/>

						<Submit label={t("add.submit")} />
					</>
				) : (
					<>
						<Field
							label={t(`${kind}Handle`)}
							htmlFor="handle"
							hint={t(`${kind}HandleHint`)}
						>
							<Input
								id="handle"
								name={
									kind === "paypal"
										? "payPalHandle"
										: "satispayHandle"
								}
								placeholder={HANDLE_PLACEHOLDER[kind]}
								autoComplete="off"
								spellCheck={false}
								required
							/>
						</Field>

						<Submit label={t("add.submit")} />
					</>
				)}
			</div>

			{/* Used only when the bank could not be derived and the user gave
			    no name of their own. */}
			<input
				type="hidden"
				name="defaultName"
				value={t(`kind.${kind}`)}
			/>

			<FormError
				message={state.error ? t("invalid") : undefined}
			/>
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<div className="flex items-end">
			<Button
				type="submit"
				disabled={pending}
				className={`w-full ${pending ? "anim-busy" : ""}`}
			>
				{label} →
			</Button>
		</div>
	)
}
