"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	saveCodeAction,
	type CodeFormState,
} from "@/app/(app)/link/codes/actions"
import { SubmitButton } from "@/components/submit-button"
import {
	Field,
	FormError,
	Input,
	Select,
} from "@/components/ui/field"
import type { PaymentCode } from "@/lib/api/payment-codes"

/**
 * Everything a code asks for. Amount and account live here, on the server;
 * the public link can only add labels, so this form is the only place a price
 * is ever set.
 */
export function CodeForm({
	code,
	accounts,
}: {
	code: PaymentCode | null
	accounts: { id: string; displayName: string }[]
}) {
	const t = useTranslations("codes")
	const common = useTranslations("common")
	const [state, action] = useActionState<CodeFormState, FormData>(
		saveCodeAction.bind(null, code?.id ?? null),
		{},
	)
	const errorFor = (field: CodeFormState["field"]) =>
		state.field === field && state.error
			? t(state.error.replace("codes.", ""))
			: undefined

	return (
		<form action={action} className="flex flex-col gap-4">
			<div className="grid gap-4 sm:grid-cols-2">
				<Field
					label={t("code")}
					htmlFor="code"
					hint={t("codeHint")}
					error={errorFor("code")}
				>
					<Input
						id="code"
						name="code"
						required
						maxLength={20}
						pattern="[A-Za-z0-9]{3,20}"
						autoCapitalize="characters"
						defaultValue={code?.code}
						className="font-mono uppercase"
					/>
				</Field>
				<Field
					label={t("titleField")}
					htmlFor="title"
					hint={t("titleHint")}
					error={errorFor("title")}
				>
					<Input
						id="title"
						name="title"
						required
						maxLength={140}
						defaultValue={code?.title}
					/>
				</Field>
				<Field
					label={t("amount")}
					htmlFor="amount"
					error={errorFor("amount")}
				>
					<Input
						id="amount"
						name="amount"
						inputMode="decimal"
						required
						defaultValue={code?.amount}
					/>
				</Field>
				<Field
					label={t("currency")}
					htmlFor="currency"
					error={errorFor("currency")}
				>
					<Input
						id="currency"
						name="currency"
						maxLength={3}
						required
						defaultValue={code?.currency ?? "EUR"}
						className="uppercase"
					/>
				</Field>
				<Field label={t("account")} htmlFor="payoutAccountId">
					<Select
						id="payoutAccountId"
						name="payoutAccountId"
						defaultValue={code?.payoutAccountId ?? ""}
					>
						<option value="">
							{t("defaultAccount")}
						</option>
						{accounts.map((account) => (
							<option
								key={account.id}
								value={account.id}
							>
								{account.displayName}
							</option>
						))}
					</Select>
				</Field>
				<Field
					label={t("maxQuantity")}
					htmlFor="maxQuantity"
					hint={t("maxQuantityHint")}
					error={errorFor("maxQuantity")}
				>
					<Input
						id="maxQuantity"
						name="maxQuantity"
						type="number"
						min={1}
						max={99}
						defaultValue={code?.maxQuantity ?? 1}
					/>
				</Field>
				<Field
					label={t("validUntil")}
					htmlFor="validUntil"
					optional={common("optional")}
					error={errorFor("validUntil")}
				>
					<Input
						id="validUntil"
						name="validUntil"
						type="date"
						defaultValue={code?.validUntil?.slice(0, 10)}
					/>
				</Field>
				<Field
					label={t("maxPayments")}
					htmlFor="maxPayments"
					optional={common("optional")}
					hint={t("maxPaymentsHint")}
					error={errorFor("maxPayments")}
				>
					<Input
						id="maxPayments"
						name="maxPayments"
						type="number"
						min={1}
						defaultValue={code?.maxPayments ?? undefined}
					/>
				</Field>
			</div>
			{code ? (
				<Field label={t("state")} htmlFor="isActive">
					<Select
						id="isActive"
						name="isActive"
						defaultValue={code.isActive ? "on" : "off"}
					>
						<option value="on">{t("active")}</option>
						<option value="off">{t("inactive")}</option>
					</Select>
				</Field>
			) : null}
			<FormError
				messageKey={state.field ? undefined : state.error}
			/>
			{state.saved ? (
				<p role="status" className="text-meta font-bold">
					{t("saved")}
				</p>
			) : null}
			<SubmitButton className="self-start">
				{code ? t("save") : t("create")}
			</SubmitButton>
		</form>
	)
}
