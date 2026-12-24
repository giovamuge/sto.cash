"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	requestPaymentAction,
	type CodeRequestState,
} from "@/app/[slug]/[code]/actions"
import { SubmitButton } from "@/components/submit-button"
import { Field, Input } from "@/components/ui/field"

/**
 * Who is paying, as the link prefilled it and the payer may correct it. The
 * reference travels hidden: it is the sender's id for the order, not
 * something the payer types.
 */
export function CodeRequestForm({
	slug,
	code,
	maxQuantity,
	prefill,
}: {
	slug: string
	code: string
	maxQuantity: number
	prefill: {
		reference?: string
		name?: string
		email?: string
		quantity: number
	}
}) {
	const t = useTranslations("codePage")
	const [state, action] = useActionState<
		CodeRequestState,
		FormData
	>(requestPaymentAction.bind(null, slug, code), {})

	return (
		<form action={action} className="flex flex-col gap-3.5">
			{prefill.reference ? (
				<input
					type="hidden"
					name="reference"
					value={prefill.reference}
				/>
			) : null}
			{maxQuantity > 1 ? (
				<Field label={t("quantity")} htmlFor="quantity">
					<Input
						id="quantity"
						name="quantity"
						type="number"
						inputMode="numeric"
						min={1}
						max={maxQuantity}
						defaultValue={prefill.quantity}
						required
					/>
				</Field>
			) : null}
			<Field
				label={t("name")}
				htmlFor="name"
				optional={t("optional")}
			>
				<Input
					id="name"
					name="name"
					autoComplete="name"
					maxLength={120}
					defaultValue={prefill.name}
				/>
			</Field>
			<Field
				label={t("email")}
				htmlFor="email"
				optional={t("optional")}
				hint={t("emailHint")}
			>
				<Input
					id="email"
					name="email"
					type="email"
					autoComplete="email"
					maxLength={254}
					defaultValue={prefill.email}
				/>
			</Field>
			<p
				role="alert"
				className="min-h-4 text-meta font-bold text-ember"
			>
				{state.error ? t(`errors.${state.error}`) : null}
			</p>
			<SubmitButton size="lg" className="w-full">
				{t("submit")}
			</SubmitButton>
		</form>
	)
}
