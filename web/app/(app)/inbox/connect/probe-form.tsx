"use client"

import { useActionState, useState } from "react"
import { useTranslations } from "next-intl"

import {
	sendProbeAction,
	type ConnectState,
} from "@/app/(app)/inbox/connect/actions"
import { CopyButton } from "@/components/copy-button"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Textarea } from "@/components/ui/field"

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
	const [state, action] = useActionState<ConnectState, FormData>(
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
					<label
						key={option}
						className="press flex cursor-pointer items-start gap-3 rounded-tile border-2 border-ink bg-paper-50 p-3 has-[:checked]:bg-honey"
					>
						<input
							type="radio"
							name="mode"
							value={option}
							checked={mode === option}
							onChange={() => setMode(option)}
							className="mt-1"
						/>
						<span className="flex flex-col gap-0.5">
							<span className="text-sm font-bold">
								{t(`mode.${option}.name`)}
							</span>
							<span className="text-xs text-ink-700">
								{t(`mode.${option}.hint`)}
							</span>
						</span>
					</label>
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
				<div className="flex flex-col gap-2 rounded-tile border-2 border-dashed border-paper-400 bg-paper-100 p-3">
					<p className="text-xs">{t("markerHint")}</p>
					<span className="inline-flex w-fit items-center gap-2 rounded-tile border-2 border-ink bg-paper-200 px-2 py-1">
						<code className="font-mono text-xs font-bold">
							{MARKER}
						</code>
						<CopyButton
							value={MARKER}
							label={common("copy")}
							copiedLabel={common("copied")}
							size="xs"
						/>
					</span>
				</div>
			)}

			<FormError messageKey={state.error} />

			<div className="flex justify-end">
				<SubmitButton>{t("send")} →</SubmitButton>
			</div>
		</form>
	)
}
