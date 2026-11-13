"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import { createTemplateAction } from "@/app/(app)/payout-methods/[id]/actions"
import type { FormState } from "@/lib/form"
import { SubmitButton } from "@/components/submit-button"
import {
	Field,
	FormError,
	Input,
	Textarea,
} from "@/components/ui/field"

export function TemplateForm({ sourceId }: { sourceId: string }) {
	const t = useTranslations("account.templates")
	const [state, action] = useActionState<FormState, FormData>(
		createTemplateAction,
		{},
	)

	return (
		<form
			action={action}
			className="space-y-3 border-t-1.5 border-paper-300 pt-3.5"
		>
			<input type="hidden" name="sourceId" value={sourceId} />

			<Field label={t("name")} htmlFor="template-name">
				<Input
					id="template-name"
					name="name"
					placeholder={t("namePlaceholder")}
					required
				/>
			</Field>

			<Field label={t("bodyText")} htmlFor="template-body">
				<Textarea
					id="template-body"
					name="bodyText"
					rows={6}
					spellCheck={false}
					placeholder={t("bodyPlaceholder", {
						amount: "{{amount}}",
						iban: "{{iban}}",
						token: "{{token}}",
					})}
					required
				/>
			</Field>

			<FormError messageKey={state.error} />
			<SubmitButton variant="outline" size="sm">
				{t("add")}
			</SubmitButton>
		</form>
	)
}
