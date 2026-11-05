"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	updateProfileAction,
	type UserProfileState,
} from "@/app/(app)/settings/profile-actions"
import { SubmitButton } from "@/components/submit-button"
import {
	Field,
	FormError,
	FormSuccess,
	Input,
} from "@/components/ui/field"
import type { User } from "@/lib/api/types"
import { NoteBox } from "@/components/ui/section-parts"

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
	const [state, action] = useActionState<
		UserProfileState,
		FormData
	>(updateProfileAction, {})

	return (
		<form
			action={action}
			className="flex flex-col gap-3.5 px-4 py-4.5"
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
					placeholder={t("callbackPlaceholder", {
						token: "{token}",
					})}
					autoComplete="off"
					spellCheck={false}
					className="font-token"
				/>
			</Field>

			<NoteBox as="p" className="px-3 py-2 text-meta">
				{t("callbackPlaceholders")}{" "}
				<code className="font-mono">
					{"{token} {amount} {status}"}
				</code>
			</NoteBox>

			<FormError messageKey={state.error} />
			<FormSuccess>
				{state.saved ? t("saved") : null}
			</FormSuccess>

			<div className="flex justify-end">
				<SubmitButton>{common("save")}</SubmitButton>
			</div>
		</form>
	)
}
