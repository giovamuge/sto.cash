"use client"

import { useActionState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	createApiKeyAction,
	type KeyState,
} from "@/app/(app)/settings/actions"
import { CopyButton } from "@/components/copy-button"
import { Button } from "@/components/ui/button"
import { Field, FormError, Input } from "@/components/ui/field"

export function ApiKeyForm() {
	const t = useTranslations("settings.apiKeys")
	const common = useTranslations("common")
	const [state, action] = useActionState<KeyState, FormData>(
		createApiKeyAction,
		{},
	)

	return (
		<div className="space-y-3 border-t-2 border-black pt-4">
			{state.secret ? (
				<div className="space-y-2 border-2 border-black bg-golden-bell-100 p-3">
					<p className="text-sm font-bold">
						{t("secretOnce")}
					</p>
					<code className="font-token block break-all text-sm">
						{state.secret}
					</code>
					<CopyButton
						value={state.secret}
						label={common("copy")}
						copiedLabel={common("copied")}
					/>
				</div>
			) : null}

			<form
				action={action}
				className="flex flex-wrap items-end gap-3"
			>
				<div className="min-w-[12rem] flex-1">
					<Field label={t("name")} htmlFor="key-name">
						<Input
							id="key-name"
							name="name"
							placeholder="Deploy script"
							required
						/>
					</Field>
				</div>
				<Submit label={t("create")} />
			</form>

			<FormError
				message={
					state.error ? common("genericError") : undefined
				}
			/>
		</div>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button type="submit" variant="outline" disabled={pending}>
			{label}
		</Button>
	)
}
