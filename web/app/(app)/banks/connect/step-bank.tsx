"use client"

import { SubmitButton } from "@/components/submit-button"
import { useActionState, useState } from "react"
import { useTranslations } from "next-intl"

import {
	createSourceAction,
	type ConnectState,
} from "@/app/(app)/banks/connect/actions"
import { Field, FormError, Input } from "@/components/ui/field"
import { cn } from "@/lib/cn"
import type { BankTemplate } from "@/lib/banks/catalog"
import type { FilterFormat } from "@/lib/api/types"

const CUSTOM = "custom"

/**
 * Which bank's mail to watch. Picking one from the catalog fills in everything
 * a person could not be expected to know — the domain it writes from, the
 * words that mark a transfer — and leaves it editable underneath, because a
 * catalog can be out of date and the user holds a real notification to check
 * against. "Another bank" asks for the one thing that cannot be guessed.
 */
export function StepBank({
	catalog,
	mailboxId,
	filterFormat,
	account,
	suggested,
}: {
	catalog: readonly BankTemplate[]
	mailboxId: string
	filterFormat: FilterFormat
	account?: string
	suggested?: string
}) {
	const t = useTranslations("connect.bank")
	const [state, action] = useActionState<ConnectState, FormData>(
		createSourceAction,
		{},
	)
	// Nothing is pre-selected without a reason: guessing the first bank in the
	// list would read as a recommendation.
	const [picked, setPicked] = useState(suggested ?? "")
	const bank = catalog.find((entry) => entry.id === picked) ?? null

	return (
		<form
			action={action}
			className="flex flex-col gap-5 p-4 sm:p-6"
		>
			<input type="hidden" name="mailbox" value={mailboxId} />
			<input
				type="hidden"
				name="filterFormat"
				value={filterFormat}
			/>
			{account ? (
				<input type="hidden" name="account" value={account} />
			) : null}

			<fieldset className="flex flex-col gap-2">
				<legend className="micro-label mb-1.5">
					{t("pick")}
				</legend>
				<div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
					{[
						...catalog.map((entry) => ({
							id: entry.id,
							name: entry.name,
						})),
						{
							id: CUSTOM,
							name: t("other"),
						},
					].map((entry) => (
						<button
							key={entry.id}
							type="button"
							aria-pressed={picked === entry.id}
							onClick={() => setPicked(entry.id)}
							className={cn(
								"press rounded-tile border-2 border-ink p-3 text-left text-xs font-bold",
								picked === entry.id
									? "bg-honey"
									: "bg-paper-50 hover:bg-paper-200",
							)}
						>
							{entry.name}
						</button>
					))}
				</div>
			</fieldset>

			{/* Keyed so a new pick replaces the defaults rather than keeping edits. */}
			<div
				key={picked}
				className={cn(
					"flex flex-col gap-4",
					!picked && "hidden",
				)}
			>
				<Field label={t("name")} htmlFor="displayName">
					<Input
						id="displayName"
						name="displayName"
						defaultValue={bank?.name ?? ""}
						placeholder="Banca Sella"
						required
					/>
				</Field>

				{bank ? (
					<details className="rounded-tile border-2 border-dashed border-paper-400 bg-paper-100 p-3">
						<summary className="cursor-pointer text-xs font-bold text-ink-700">
							{t("details", {
								sender: bank.senderPattern,
							})}
						</summary>
						<SourceFields bank={bank} />
					</details>
				) : (
					<SourceFields bank={null} />
				)}
			</div>

			<FormError messageKey={state.error} />
			{picked ? (
				<div className="flex justify-end">
					<SubmitButton>{t("submit")} →</SubmitButton>
				</div>
			) : null}
		</form>
	)
}

function SourceFields({ bank }: { bank: BankTemplate | null }) {
	const t = useTranslations("connect.bank")
	const common = useTranslations("common")

	return (
		<div className="mt-3 flex flex-col gap-4">
			<Field
				label={t("sender")}
				hint={t("senderHint")}
				htmlFor="senderPattern"
			>
				<Input
					id="senderPattern"
					name="senderPattern"
					defaultValue={bank?.senderPattern ?? ""}
					placeholder="@banca.it"
					spellCheck={false}
					autoCapitalize="none"
					required
				/>
			</Field>
			<Field
				label={t("keywords")}
				hint={t("keywordsHint")}
				htmlFor="contentKeywords"
				optional={common("optional")}
			>
				<Input
					id="contentKeywords"
					name="contentKeywords"
					defaultValue={
						bank?.contentKeywords.join(", ") ??
						"bonifico, accredito"
					}
					placeholder="bonifico, accredito"
				/>
			</Field>
			{bank?.amountLabel ? (
				<input
					type="hidden"
					name="amountLabel"
					value={bank.amountLabel}
				/>
			) : null}
		</div>
	)
}
