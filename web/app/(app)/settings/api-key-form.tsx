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
		<div className="flex flex-col gap-3 p-4">
			{/* The secret exists on screen exactly once, so it is stated as
			    loudly as the console states an issued token. */}
			{state.secret ? (
				<div className="anim-pop flex flex-wrap items-center gap-3 rounded-[14px] border-2 border-ink bg-honey p-3">
					<div className="min-w-0 flex-1">
						<p className="text-[11px] font-bold uppercase tracking-[0.08em]">
							{t("secretOnce")}
						</p>
						<code className="mt-1 block break-all font-mono text-xs font-bold">
							{state.secret}
						</code>
					</div>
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
				<Field
					label={t("name")}
					htmlFor="key-name"
					className="min-w-[12rem] flex-1"
				>
					<Input
						id="key-name"
						name="name"
						placeholder="Deploy script"
						required
					/>
				</Field>
				<Submit label={`+ ${t("create")}`} />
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
		<Button
			type="submit"
			variant="outline"
			disabled={pending}
			className={pending ? "anim-busy" : undefined}
		>
			{label}
		</Button>
	)
}
