"use client"

import { useActionState, useState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	createPaymentAction,
	type ActionState,
} from "@/app/(app)/payments/actions"
import { CopyButton } from "@/components/copy-button"
import { Button } from "@/components/ui/button"
import {
	Field,
	FormError,
	Input,
	Select,
} from "@/components/ui/field"
import type { PayoutAccount } from "@/lib/api/payouts"

const CURRENCIES = ["EUR", "USD", "GBP", "CHF"]

/**
 * Creating a payment, inline above the ledger it adds a row to.
 *
 * Three fields are on screen and the rest are behind a disclosure, because
 * amount, who owes it and where it lands are the whole of the common case —
 * currency has a default and the payer IBAN is an opt-in that only matters
 * when a bank strips the reference. Success stays on this page: the token
 * appears where the form was, next to the row that just arrived below.
 */
export function PaymentForm({
	accounts,
}: {
	accounts: readonly PayoutAccount[]
}) {
	const t = useTranslations("payments")
	const common = useTranslations("common")
	const [advanced, setAdvanced] = useState(false)
	const [currency, setCurrency] = useState("EUR")
	const [state, action] = useActionState<ActionState, FormData>(
		createPaymentAction,
		{},
	)

	const defaultAccount =
		accounts.find((account) => account.isDefault) ?? accounts[0]

	return (
		<>
			<form
				action={action}
				className="flex flex-col gap-3.5 px-4 py-[18px]"
			>
				<div className="grid gap-3.5 sm:grid-cols-[1fr_2fr_1fr]">
					<Field
						label={t("amountWithCurrency", { currency })}
						htmlFor="amount"
					>
						<Input
							id="amount"
							name="amount"
							// Not type="number": it refuses the comma an
							// Italian keyboard produces, so a correct amount
							// reads as invalid. The action parses both.
							type="text"
							inputMode="decimal"
							placeholder="120.00"
							autoComplete="off"
							className="font-bold"
							required
						/>
					</Field>

					<Field label={t("payerName")} htmlFor="payerName">
						<Input
							id="payerName"
							name="payerName"
							placeholder={t("payerNamePlaceholder")}
							autoComplete="off"
						/>
					</Field>

					<Field
						label={t("account")}
						htmlFor="payoutAccountId"
					>
						{accounts.length === 0 ? (
							<p className="rounded-xl border-2 border-dashed border-paper-400 px-2.5 py-2 text-[11px] text-ink-600">
								{t("noMethods")}
							</p>
						) : (
							<Select
								id="payoutAccountId"
								name="payoutAccountId"
								defaultValue={defaultAccount?.id}
							>
								{accounts.map((account) => (
									<option
										key={account.id}
										value={account.id}
									>
										{account.displayName}
									</option>
								))}
							</Select>
						)}
					</Field>
				</div>

				<div>
					<button
						type="button"
						onClick={() => setAdvanced((open) => !open)}
						aria-expanded={advanced}
						className="press bg-transparent text-[11px] font-bold text-ember underline decoration-2 underline-offset-2"
					>
						{advanced
							? t("advancedHide")
							: t("advancedShow")}
					</button>
				</div>

				{advanced ? (
					<div className="anim-reveal grid gap-3.5 rounded-[14px] border-2 border-dashed border-paper-400 bg-paper-100 p-3.5 sm:grid-cols-[1fr_2fr]">
						<Field
							label={t("currency")}
							htmlFor="currency"
						>
							<Select
								id="currency"
								name="currency"
								value={currency}
								onChange={(event) =>
									setCurrency(event.target.value)
								}
								className="bg-paper-50"
							>
								{CURRENCIES.map((code) => (
									<option key={code} value={code}>
										{code}
									</option>
								))}
							</Select>
						</Field>

						<Field
							label={t("expectedIban")}
							hint={t("expectedIbanHint")}
							htmlFor="expectedPayerIban"
							optional={common("optional")}
						>
							<Input
								id="expectedPayerIban"
								name="expectedPayerIban"
								placeholder="IT60X0542811101000000123456"
								className="bg-paper-50 font-token uppercase"
								autoComplete="off"
								spellCheck={false}
							/>
						</Field>
					</div>
				) : (
					// The value still has to submit while the panel is closed.
					<input
						type="hidden"
						name="currency"
						value={currency}
					/>
				)}

				<FormError
					message={state.error ? t(state.error) : undefined}
				/>

				<div className="flex justify-end">
					<Submit label={t("create")} />
				</div>
			</form>

			{state.created ? (
				<IssuedToken
					token={state.created.token}
					copy={common("copy")}
					copied={common("copied")}
				/>
			) : null}
		</>
	)
}

/**
 * The token, the moment it exists.
 *
 * It is shown at display size because it is about to be typed by hand into a
 * bank's reference field, and stated twice — once large, once as the canonical
 * string — so the reader can see that the two are the same thing.
 */
function IssuedToken({
	token,
	copy,
	copied,
}: {
	token: string
	copy: string
	copied: string
}) {
	const t = useTranslations("payments")

	return (
		<div className="anim-pop flex flex-wrap items-center gap-5 border-t-2 border-dashed border-paper-400 bg-paper-200 p-4">
			<div>
				<div className="micro-label">{t("tokenIssued")}</div>
				<div className="font-mono text-2xl font-extrabold tracking-[0.02em]">
					{token}
				</div>
			</div>
			<div className="max-w-[52ch] flex-1 border-l-2 border-ink pl-5 text-xs text-ink-700">
				<p>
					{t("tokenCanonical")}:{" "}
					<strong className="font-mono text-ink">
						{token}
					</strong>
				</p>
				<p className="mt-1">{t("tokenInstructions")}</p>
			</div>
			<CopyButton
				value={token}
				label={copy}
				copiedLabel={copied}
			/>
		</div>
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
