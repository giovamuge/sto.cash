import { getTranslations } from "next-intl/server"

import { revokeApiKeyAction } from "@/app/(app)/settings/actions"
import { ApiKeyForm } from "@/app/(app)/settings/api-key-form"
import { ActionForm } from "@/components/action-form"
import { DateTime } from "@/components/date-time"
import { SubmitButton } from "@/components/submit-button"
import { StatusLabel } from "@/components/ui/badge"
import { FormGroup, FormNote } from "@/components/ui/form-rows"
import type { listApiKeys } from "@/lib/api/api-keys"

type ApiKey = Awaited<ReturnType<typeof listApiKeys>>[number]

/** The account's API keys, revoked ones included, and the form for a new one. */
export async function ApiKeysGroup({
	keys,
}: {
	keys: readonly ApiKey[]
}) {
	const t = await getTranslations("settings")
	const activeKeys = keys.filter((key) => !key.revokedAt)

	return (
		<FormGroup title={t("apiKeys.title")}>
			<FormNote>{t("apiKeys.hint")}</FormNote>
			{activeKeys.length === 0 ? (
				<FormNote>{t("apiKeys.empty")}</FormNote>
			) : null}
			{keys.map((key) => (
				<ApiKeyRow key={key.id} apiKey={key} />
			))}
			<ApiKeyForm />
		</FormGroup>
	)
}

async function ApiKeyRow({ apiKey }: { apiKey: ApiKey }) {
	const t = await getTranslations("settings")
	const common = await getTranslations("common")

	return (
		<div className="flex flex-wrap items-center gap-x-3.5 gap-y-1 border-t-1.5 border-paper-300 py-2.5">
			<span className="min-w-0 flex-1 basis-44 break-all font-mono text-meta font-bold">
				{apiKey.name}{" "}
				<span className="font-medium text-ink-600">
					{apiKey.keyPreview}…
				</span>
				{apiKey.test ? (
					<span className="ml-1.5 rounded-tile bg-paper-200 px-1.5 py-0.5 font-sans text-xs">
						{t("apiKeys.testBadge")}
					</span>
				) : null}
			</span>
			<span className="text-xs text-ink-600">
				{t("apiKeys.created")}{" "}
				<DateTime value={apiKey.createdAt} style="medium" /> ·{" "}
				{t("apiKeys.lastUsed")}{" "}
				{apiKey.lastUsedAt ? (
					<DateTime
						value={apiKey.lastUsedAt}
						style="medium"
					/>
				) : (
					t("apiKeys.never")
				)}
			</span>
			{apiKey.revokedAt ? (
				<StatusLabel tone="closed">
					{t("apiKeys.revoked")}
				</StatusLabel>
			) : (
				<ActionForm action={revokeApiKeyAction}>
					<input
						type="hidden"
						name="id"
						value={apiKey.id}
					/>
					<SubmitButton
						variant="ghost"
						size="xs"
						aria-label={common("named", {
							label: t("apiKeys.revoke"),
							name: apiKey.name,
						})}
						className="h-auto px-0 text-ember no-underline hover:text-ember-600"
					>
						{t("apiKeys.revoke")}
					</SubmitButton>
				</ActionForm>
			)}
		</div>
	)
}
