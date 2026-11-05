"use client"

import { useActionState, useState } from "react"
import { useTranslations } from "next-intl"

import { sendProbeAction } from "@/app/(app)/inbox/connect/actions"
import type { FormState } from "@/lib/form"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Textarea } from "@/components/ui/field"
import { ChoiceCard } from "@/components/ui/choice-card"
import { CopyableValue } from "@/components/copyable-value"
import { NoteBox } from "@/components/ui/section-parts"

const MARKER = "[StoCash-Verify]"

type Mode = "keywords" | "sender"

/**
 * How the owner's own filter picks the mail, so the test can pass it. A test
 * from sto.cash never comes from the bank: a filter by words is satisfied by
 * putting those words in the test, a filter by sender only by letting the
 * marker through as well.
 */
export function ProbeForm({
	mailboxId,
	account,
	keywords,
}: {
	mailboxId: string
	account?: string
	keywords: readonly string[]
}) {
	const t = useTranslations("connect.filter")
	const common = useTranslations("common")
	// Words are the common case and the stronger test: the probe then
	// passes the owner's real rule, not a second one beside it.
	const [mode, setMode] = useState<Mode>("keywords")
	const [state, action] = useActionState<FormState, FormData>(
		sendProbeAction,
		{},
	)

	return (
		<form action={action} className="flex flex-col gap-4">
			<input type="hidden" name="mailbox" value={mailboxId} />
			{account ? (
				<input type="hidden" name="account" value={account} />
			) : null}

			<fieldset className="flex flex-col gap-1.5">
				<legend className="micro-label mb-1.5">
					{t("mode.legend")}
				</legend>
				{(["keywords", "sender"] as const).map((option) => (
					<ChoiceCard
						key={option}
						className="items-start"
						inputClassName="mt-1"
						name="mode"
						value={option}
						checked={mode === option}
						onChange={() => setMode(option)}
					>
						<span className="flex flex-col gap-0.5">
							<span className="text-body font-bold">
								{t(`mode.${option}.name`)}
							</span>
							<span className="text-meta text-ink-700">
								{t(`mode.${option}.hint`)}
							</span>
						</span>
					</ChoiceCard>
				))}
			</fieldset>

			{mode === "keywords" ? (
				<Field
					label={t("keywords")}
					hint={t("keywordsHint")}
					htmlFor="probe-keywords"
				>
					<Textarea
						id="probe-keywords"
						name="keywords"
						rows={3}
						defaultValue={keywords.join("\n")}
						placeholder={t("keywordsPlaceholder")}
					/>
				</Field>
			) : (
				<NoteBox className="flex flex-col gap-2">
					<p className="text-meta">{t("markerHint")}</p>
					<CopyableValue
						value={MARKER}
						copy={common("copy")}
						copied={common("copied")}
						accessibleLabel={common("copyNamed", {
							name: MARKER,
						})}
						className="w-fit"
					/>
				</NoteBox>
			)}

			<FormError messageKey={state.error} />

			<div className="flex justify-end">
				<SubmitButton>{t("send")} →</SubmitButton>
			</div>
		</form>
	)
}
