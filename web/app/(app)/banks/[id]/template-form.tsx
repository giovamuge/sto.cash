"use client"

import { useActionState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	createTemplateAction,
	type ActionState,
} from "@/app/(app)/banks/actions"
import { Button } from "@/components/ui/button"
import {
	Field,
	FormError,
	Input,
	Textarea,
} from "@/components/ui/field"

export function TemplateForm({ sourceId }: { sourceId: string }) {
	const t = useTranslations("banks.templates")
	const [state, action] = useActionState<ActionState, FormData>(
		createTemplateAction,
		{},
	)

	return (
		<form action={action} className="space-y-3 p-4">
			<input type="hidden" name="sourceId" value={sourceId} />

			<Field label={t("name")} htmlFor="template-name">
				<Input
					id="template-name"
					name="name"
					placeholder="Bonifico SEPA"
					required
				/>
			</Field>

			<Field label={t("bodyText")} htmlFor="template-body">
				<Textarea
					id="template-body"
					name="bodyText"
					rows={6}
					spellCheck={false}
					placeholder={
						"Importo: {{amount}}\nIBAN ordinante: {{iban}}\nCausale: {{token}}"
					}
					required
				/>
			</Field>

			<FormError
				message={state.error ? t("noPlaceholder") : undefined}
			/>
			<Submit label={t("add")} />
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button
			type="submit"
			variant="outline"
			size="sm"
			disabled={pending}
			className={pending ? "anim-busy" : undefined}
		>
			{label}
		</Button>
	)
}
