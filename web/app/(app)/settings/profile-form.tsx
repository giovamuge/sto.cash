"use client"

import { useActionState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	updateProfileAction,
	type ProfileState,
} from "@/app/(app)/settings/profile-actions"
import { Button } from "@/components/ui/button"
import { Field, FormError, Input } from "@/components/ui/field"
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
		<form action={action} className="space-y-4">
			<Field label={t("email")} htmlFor="email">
				<Input
					id="email"
					value={user.email}
					readOnly
					disabled
					className="bg-neutral-100"
				/>
			</Field>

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

			<p className="border-l-4 border-black bg-golden-bell-50 px-3 py-2 text-xs">
				{t("callbackPlaceholders")}{" "}
				<code className="font-token">
					{"{token} {amount} {status}"}
				</code>
			</p>

			<FormError
				message={state.error ? t(state.error) : undefined}
			/>
			{state.saved ? (
				<p className="border-2 border-black bg-green-200 px-3 py-2 text-sm font-semibold">
					{t("saved")}
				</p>
			) : null}

			<Submit label={common("save")} />
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button type="submit" disabled={pending}>
			{label}
		</Button>
	)
}
