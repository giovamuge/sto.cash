"use client"

import { useActionState, useState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	createBankAction,
	type ActionState,
} from "@/app/(app)/banks/actions"
import { Button } from "@/components/ui/button"
import {
	Field,
	FormError,
	Input,
	Select,
	Textarea,
} from "@/components/ui/field"
import type { BankTemplate } from "@/lib/banks/catalog"

/**
 * Picking a bank pre-fills the form and nothing more: every field stays
 * editable, and what gets submitted is an ordinary notification source with no
 * reference back to the catalog. That is what keeps a wrong or stale catalog
 * entry from becoming a wrong record — the user sees the values and corrects
 * them against a real notification before saving.
 */
export function BankForm({
	catalog,
}: {
	catalog: readonly BankTemplate[]
}) {
	const t = useTranslations("banks")
	const common = useTranslations("common")
	const [state, action] = useActionState<ActionState, FormData>(
		createBankAction,
		{},
	)
	const [selected, setSelected] = useState<BankTemplate | null>(
		null,
	)

	function pick(id: string) {
		setSelected(catalog.find((bank) => bank.id === id) ?? null)
	}

	return (
		<form action={action} className="space-y-4">
			<Field
				label={t("pick")}
				hint={t("pickHint")}
				htmlFor="bank"
			>
				<Select
					id="bank"
					defaultValue=""
					onChange={(event) => pick(event.target.value)}
				>
					<option value="">{t("custom")}</option>
					{catalog.map((bank) => (
						<option key={bank.id} value={bank.id}>
							{bank.name}
						</option>
					))}
				</Select>
			</Field>

			{/* key forces React to remount the inputs so a new pick replaces
			    the previous defaults instead of being ignored. */}
			<div key={selected?.id ?? "custom"} className="space-y-4">
				<Field label={t("displayName")} htmlFor="displayName">
					<Input
						id="displayName"
						name="displayName"
						defaultValue={selected?.name ?? ""}
						required
					/>
				</Field>

				<Field
					label={t("senderPattern")}
					hint={t("senderPatternHint")}
					htmlFor="senderPattern"
				>
					<Input
						id="senderPattern"
						name="senderPattern"
						defaultValue={selected?.senderPattern ?? ""}
						placeholder="@bank.example"
						spellCheck={false}
						required
					/>
				</Field>

				<Field
					label={t("contentKeywords")}
					hint={t("contentKeywordsHint")}
					htmlFor="contentKeywords"
					optional={common("optional")}
				>
					<Textarea
						id="contentKeywords"
						name="contentKeywords"
						rows={3}
						defaultValue={
							selected?.contentKeywords.join("\n") ?? ""
						}
					/>
				</Field>

				<details className="border-2 border-black bg-golden-bell-50 p-3">
					<summary className="cursor-pointer text-sm font-bold">
						{t("advanced")}
					</summary>
					<p className="mt-1 text-xs text-neutral-600">
						{t("advancedHint")}
					</p>
					<div className="mt-3 grid gap-3 sm:grid-cols-3">
						<Field
							label={t("amountLabel")}
							htmlFor="amountLabel"
						>
							<Input
								id="amountLabel"
								name="amountLabel"
								defaultValue={
									selected?.amountLabel ?? ""
								}
							/>
						</Field>
						<Field
							label={t("ibanLabel")}
							htmlFor="ibanLabel"
						>
							<Input
								id="ibanLabel"
								name="ibanLabel"
								defaultValue={
									selected?.ibanLabel ?? ""
								}
							/>
						</Field>
						<Field
							label={t("debtorLabel")}
							htmlFor="debtorLabel"
						>
							<Input
								id="debtorLabel"
								name="debtorLabel"
								defaultValue={
									selected?.debtorLabel ?? ""
								}
							/>
						</Field>
					</div>
				</details>
			</div>

			<Field
				label={t("mailboxAddress")}
				hint={t("mailboxAddressHint")}
				htmlFor="mailboxAddress"
			>
				<Input
					id="mailboxAddress"
					name="mailboxAddress"
					type="email"
					autoComplete="email"
					required
				/>
			</Field>

			<Field label={t("filterFormat")} htmlFor="filterFormat">
				<Select
					id="filterFormat"
					name="filterFormat"
					defaultValue="Gmail"
				>
					<option value="Gmail">Gmail</option>
					<option value="Sieve">Sieve</option>
					<option value="Manual">Manual</option>
				</Select>
			</Field>

			<FormError
				message={
					state.error ? common("genericError") : undefined
				}
			/>
			<Submit label={common("create")} />
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button type="submit" className="w-full" disabled={pending}>
			{label}
		</Button>
	)
}
