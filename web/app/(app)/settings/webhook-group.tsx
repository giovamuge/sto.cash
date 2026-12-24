import { getTranslations } from "next-intl/server"

import {
	PROFILE_FORM,
	ProfileSave,
} from "@/app/(app)/settings/profile-form"
import {
	FormGroup,
	FormNote,
	FormRow,
	rowInputClasses,
} from "@/components/ui/form-rows"

/** Where the account's events are sent, saved together with the profile. */
export async function WebhookGroup({
	callbackUrl,
}: {
	callbackUrl: string | null
}) {
	const t = await getTranslations("settings")

	return (
		<FormGroup title={t("webhook.title")}>
			<FormRow
				label={t("webhook.endpoint")}
				htmlFor="defaultCallbackUrl"
			>
				<input
					id="defaultCallbackUrl"
					name="defaultCallbackUrl"
					form={PROFILE_FORM}
					type="url"
					defaultValue={callbackUrl ?? ""}
					placeholder={t("callbackPlaceholder", {
						token: "{token}",
					})}
					autoComplete="off"
					spellCheck={false}
					aria-describedby="callback-hint"
					className={`${rowInputClasses} font-mono text-meta sm:text-meta`}
				/>
			</FormRow>
			<FormNote className="py-2">
				<span id="callback-hint">
					{t("callbackUrlHint")} {t("callbackPlaceholders")}{" "}
					<code className="font-mono">
						{"{event} {token} {amount} {status}"}
					</code>
				</span>
			</FormNote>
			<ProfileSave />
		</FormGroup>
	)
}
