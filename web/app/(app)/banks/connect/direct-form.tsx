"use client"

import { SubmitButton } from "@/components/submit-button"
import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	connectGmailAction,
	type ConnectState,
} from "@/app/(app)/banks/connect/actions"
import { Field, FormError, Input } from "@/components/ui/field"

/**
 * Connecting Gmail directly: one button to Google's own consent screen. The
 * owner grants read-only access there and nothing is typed here but, if they
 * like, which account to preselect — so no password ever reaches sto.cash.
 *
 * What StoCash will and will not do is stated right above the button, since
 * this is the one place the user grants access to their inbox. `returned` is
 * the outcome Google's round trip came back with, when it was not a success.
 */
export function DirectForm({
	account,
	returned,
}: {
	account?: string
	returned?: string
}) {
	const t = useTranslations("connect.direct")
	const [state, action] = useActionState<ConnectState, FormData>(
		connectGmailAction,
		{},
	)

	return (
		<form action={action} className="flex flex-col gap-4">
			{account ? (
				<input type="hidden" name="account" value={account} />
			) : null}

			<p className="text-sm text-ink-700">{t("intro")}</p>

			<Field
				label={t("address")}
				hint={t("addressHint")}
				htmlFor="direct-address"
			>
				<Input
					id="direct-address"
					name="address"
					type="email"
					placeholder="mario.rossi@gmail.com"
					autoComplete="email"
				/>
			</Field>

			<ul className="flex flex-col gap-1 rounded-tile border-2 border-ink bg-paper-50 p-3 text-xs">
				<li>🔒 {t("promise.readOnly")}</li>
				<li>🔎 {t("promise.onlyMatching")}</li>
				<li>🗝 {t("promise.encrypted")}</li>
				<li>↩ {t("promise.revoke")}</li>
			</ul>

			<FormError
				messageKey={
					state.error ??
					(returned
						? `connect.direct.errors.${returned}`
						: undefined)
				}
			/>
			<div className="flex justify-end">
				<SubmitButton>{t("submit")} →</SubmitButton>
			</div>
		</form>
	)
}
