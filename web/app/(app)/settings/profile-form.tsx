"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	updateProfileAction,
	type UserProfileState,
} from "@/app/(app)/settings/profile-actions"
import { Button } from "@/components/ui/button"
import { FormError, FormSuccess } from "@/components/ui/field"

export const PROFILE_FORM = "profile-form"

/**
 * The form behind the profile rows. Its inputs sit in the page's rows (name,
 * webhook endpoint) and join it through the `form` attribute, so the section
 * keeps one continuous list of rows while a single action saves them together.
 * This renders the empty form, its Save button and the outcome.
 *
 * The email address is not editable: changing it invalidates the verification
 * that proves the address belongs to this person, so it needs a flow that
 * re-proves it rather than a text field that quietly desyncs the two.
 */
export function ProfileSave() {
	const t = useTranslations("settings")
	const common = useTranslations("common")
	const [state, action, pending] = useActionState<
		UserProfileState,
		FormData
	>(updateProfileAction, {})

	return (
		<form
			id={PROFILE_FORM}
			action={action}
			className="flex flex-col gap-2.5 border-t-1.5 border-paper-300 py-3"
		>
			<FormError messageKey={state.error} />
			<FormSuccess>
				{state.saved ? t("saved") : null}
			</FormSuccess>
			<div className="flex justify-end">
				<Button
					type="submit"
					size="sm"
					disabled={pending}
					aria-busy={pending || undefined}
				>
					{common("save")}
				</Button>
			</div>
		</form>
	)
}
