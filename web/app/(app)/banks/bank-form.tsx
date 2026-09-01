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
import { SegmentedControl } from "@/components/ui/segmented"
import type { BankTemplate } from "@/lib/banks/catalog"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { FilterFormat } from "@/lib/api/types"

const FORMATS: readonly { value: FilterFormat; label: string }[] = [
	{ value: "Gmail", label: "GMAIL XML" },
	{ value: "Sieve", label: "SIEVE" },
	{ value: "Manual", label: "MANUAL" },
]

/**
 * Registering a sender to watch.
 *
 * Picking a bank from the catalog pre-fills the form and nothing more: every
 * field stays editable and what is submitted is an ordinary source with no
 * reference back to the catalog. That is what keeps a stale catalog entry from
 * becoming a wrong record — the values are on screen to be checked against a
 * real notification before saving.
 */
export function BankForm({
	catalog,
	accounts,
	defaultAccountId,
	defaultSenderPattern,
	defaultName,
}: {
	catalog: readonly BankTemplate[]
	accounts: readonly PayoutAccount[]
	defaultAccountId?: string
	defaultSenderPattern?: string
	defaultName?: string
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
	const [format, setFormat] = useState<FilterFormat>("Gmail")

	function pick(id: string) {
		setSelected(catalog.find((bank) => bank.id === id) ?? null)
	}

	return (
		<form
			action={action}
			className="grid gap-4 px-4 py-[18px] md:grid-cols-2"
		>
			<Field
				label={t("pick")}
				hint={t("pickHint")}
				htmlFor="bank"
				className="md:col-span-2"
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

			{/* key remounts the inputs so a new pick replaces the previous
			    defaults instead of being ignored. */}
			<Field
				key={`name-${selected?.id ?? "custom"}`}
				label={t("displayName")}
				htmlFor="displayName"
			>
				<Input
					id="displayName"
					name="displayName"
					defaultValue={selected?.name ?? defaultName ?? ""}
					placeholder="Intesa Sanpaolo"
					required
				/>
			</Field>

			<Field
				key={`sender-${selected?.id ?? "custom"}`}
				label={t("senderPattern")}
				hint={t("senderPatternHint")}
				htmlFor="senderPattern"
			>
				<Input
					id="senderPattern"
					name="senderPattern"
					defaultValue={
						selected?.senderPattern ??
						defaultSenderPattern ??
						""
					}
					placeholder="@intesasanpaolo.com"
					spellCheck={false}
					required
				/>
			</Field>

			<Field
				key={`keywords-${selected?.id ?? "custom"}`}
				label={t("contentKeywords")}
				hint={t("contentKeywordsHint")}
				htmlFor="contentKeywords"
				optional={common("optional")}
			>
				<Textarea
					id="contentKeywords"
					name="contentKeywords"
					rows={2}
					defaultValue={
						selected?.contentKeywords.join("\n") ?? ""
					}
					placeholder={"bonifico\naccredito"}
				/>
			</Field>

			<Field
				label={t("mailboxAddress")}
				hint={t("mailboxAddressHint")}
				htmlFor="mailboxAddress"
			>
				<Input
					id="mailboxAddress"
					name="mailboxAddress"
					type="email"
					placeholder="you@gmail.com"
					autoComplete="email"
					required
				/>
			</Field>

			<Field
				label={t("linkedAccount")}
				hint={t("linkedAccountHint")}
				htmlFor="payoutAccountId"
				className="md:col-span-2"
			>
				<Select
					id="payoutAccountId"
					name="payoutAccountId"
					defaultValue={defaultAccountId ?? ""}
				>
					<option value="">{t("noLinkedAccount")}</option>
					{accounts.map((account) => (
						<option key={account.id} value={account.id}>
							{account.displayName}
						</option>
					))}
				</Select>
			</Field>

			<details
				key={`advanced-${selected?.id ?? "custom"}`}
				className="rounded-[14px] border-2 border-dashed border-paper-400 bg-paper-100 p-3 md:col-span-2"
			>
				<summary className="cursor-pointer text-[11px] font-bold text-ember">
					{t("advanced")}
				</summary>
				<p className="mt-1 text-[11px] text-ink-600">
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
							defaultValue={selected?.amountLabel ?? ""}
							placeholder="Importo:"
							className="bg-paper-50"
						/>
					</Field>
					<Field label={t("ibanLabel")} htmlFor="ibanLabel">
						<Input
							id="ibanLabel"
							name="ibanLabel"
							defaultValue={selected?.ibanLabel ?? ""}
							placeholder="IBAN ordinante:"
							className="bg-paper-50"
						/>
					</Field>
					<Field
						label={t("debtorLabel")}
						htmlFor="debtorLabel"
					>
						<Input
							id="debtorLabel"
							name="debtorLabel"
							defaultValue={selected?.debtorLabel ?? ""}
							placeholder="Ordinante:"
							className="bg-paper-50"
						/>
					</Field>
				</div>
			</details>

			<div className="flex flex-wrap items-end justify-between gap-4 md:col-span-2">
				<div className="flex flex-col gap-1.5">
					<span className="micro-label">
						{t("filterFormat")}
					</span>
					<SegmentedControl
						value={format}
						onChange={setFormat}
						options={FORMATS}
						name="filterFormat"
					/>
				</div>
				<Submit label={t("register")} />
			</div>

			<FormError
				message={
					state.error ? common("genericError") : undefined
				}
			/>

			<p className="border-t-2 border-dashed border-paper-400 pt-3 text-[11px] text-ink-700 md:col-span-2">
				{t("filter.forwardingNote")}
			</p>
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button
			type="submit"
			disabled={pending}
			className={pending ? "anim-busy" : undefined}
		>
			{label} →
		</Button>
	)
}
