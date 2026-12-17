"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	createApiKeyAction,
	type KeyState,
} from "@/app/(app)/settings/actions"
import { CopyButton } from "@/components/copy-button"
import { SubmitButton } from "@/components/submit-button"
import { FormError } from "@/components/ui/field"
import { FormRow, rowInputClasses } from "@/components/ui/form-rows"

/** Name a key and create it; the secret is shown once, right under the list. */
export function ApiKeyForm() {
	const t = useTranslations("settings.apiKeys")
	const common = useTranslations("common")
	const [state, action] = useActionState<KeyState, FormData>(
		createApiKeyAction,
		{},
	)

	return (
		<>
			{/* The secret exists on screen exactly once, so it is stated as
			    loudly as the console states an issued token. */}
			{state.secret ? (
				<div className="anim-pop flex flex-wrap items-center gap-3 border-t-1.5 border-paper-300 bg-honey px-3 py-3">
					<div className="min-w-0 flex-1">
						<p className="text-meta font-bold">
							{t("secretOnce")}
						</p>
						<code className="mt-1 block break-all font-mono text-meta font-bold">
							{state.secret}
						</code>
					</div>
					<CopyButton
						value={state.secret}
						label={common("copy")}
						copiedLabel={common("copied")}
						accessibleLabel={common("copyNamed", {
							name: t("title"),
						})}
					/>
				</div>
			) : null}

			<form action={action}>
				<FormRow label={t("name")} htmlFor="key-name">
					<input
						id="key-name"
						name="name"
						placeholder={t("namePlaceholder")}
						required
						className={rowInputClasses}
					/>
					<SubmitButton variant="outline" size="sm">
						{`+ ${t("create")}`}
					</SubmitButton>
				</FormRow>
				<label className="flex items-start gap-2 px-3 pb-3 text-xs">
					<input
						type="checkbox"
						name="test"
						className="mt-0.5 h-4 w-4 accent-ink"
					/>
					<span>
						<span className="block font-bold">
							{t("test")}
						</span>
						{t("testHint")}
					</span>
				</label>
				<FormError messageKey={state.error} />
			</form>
		</>
	)
}
