"use client"

import { useActionState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	updateProfileAction,
	type ProfileState,
} from "@/app/(app)/settings/profile-actions"
import { Button } from "@/components/ui/button"
import {
	Field,
	FormError,
	FormSuccess,
	Input,
} from "@/components/ui/field"
import type { User } from "@/lib/api/types"

/**
 * The account's own details, editable in place.
 *
 * The email address is shown but not editable: changing it invalidates the
 * verification that proves the address belongs to this person, so it needs a
 * flow that re-proves it rather than a text field that quietly desyncs the two.
 */
export function ProfileForm({ user }: { user: User }) {
	const t = useTranslations("settings")
	const common = useTranslations("common")
	const [state, action] = useActionState<ProfileState, FormData>(
		updateProfileAction,
		{},
	)

	return (
		<form
			action={action}
			className="flex flex-col gap-3.5 px-4 py-[18px]"
		>
			<div className="grid gap-3.5 sm:grid-cols-2">
				<Field
					label={t("displayName")}
					hint={t("displayNameHint")}
					htmlFor="displayName"
					optional={common("optional")}
				>
					<Input
						id="displayName"
						name="displayName"
						defaultValue={user.displayName ?? ""}
						autoComplete="name"
					/>
				</Field>

				<Field label={t("email")} htmlFor="email">
					<Input
						id="email"
						value={user.email}
						readOnly
						disabled
						className="bg-paper-200"
					/>
				</Field>
			</div>

			<Field
				label={t("callbackUrl")}
				hint={t("callbackUrlHint")}
				htmlFor="defaultCallbackUrl"
				optional={common("optional")}
			>
				<Input
					id="defaultCallbackUrl"
					name="defaultCallbackUrl"
					type="url"
					defaultValue={user.defaultCallbackUrl ?? ""}
					placeholder="https://example.com/hook?token={token}"
					autoComplete="off"
					spellCheck={false}
					className="font-token"
				/>
			</Field>

			<p className="rounded-[14px] border-2 border-dashed border-paper-400 bg-paper-100 px-3 py-2 text-[11px]">
				{t("callbackPlaceholders")}{" "}
				<code className="font-mono">
					{"{token} {amount} {status}"}
				</code>
			</p>

			<FormError
				message={state.error ? t(state.error) : undefined}
			/>
			<FormSuccess
				message={state.saved ? t("saved") : undefined}
			/>

			<div className="flex justify-end">
				<Submit label={common("save")} />
			</div>
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button
			type="submit"
			disabled={pending}
			className={pending ? "anim-busy" : undefined}
		>
			{label}
		</Button>
	)
}
