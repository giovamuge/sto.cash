"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	addBanksAction,
	type ConnectState,
} from "@/app/(app)/email/connect/actions"
import { SubmitButton } from "@/components/submit-button"
import { FormError } from "@/components/ui/field"
import type { BankTemplate } from "@/lib/banks/catalog"

/**
 * Which banks write to this email. Several at once, so the filter imported
 * next carries all of them. Only the catalog: the sender each bank writes
 * from is ours to know, not the owner's to type, and a bank that is missing
 * is reported rather than improvised.
 *
 * A bank already on this email is shown, ticked and fixed, so adding one
 * later does not read as starting over.
 */
export function StepBanks({
	catalog,
	mailboxId,
	linked,
	account,
	suggested,
}: {
	catalog: readonly BankTemplate[]
	mailboxId: string
	/** Catalog ids already on this mailbox. */
	linked: readonly string[]
	account?: string
	suggested?: string
}) {
	const t = useTranslations("connect.banks")
	const [state, action] = useActionState<ConnectState, FormData>(
		addBanksAction,
		{},
	)

	return (
		<form
			action={action}
			className="flex flex-col gap-5 p-4 sm:p-6"
		>
			<input type="hidden" name="mailbox" value={mailboxId} />
			{account ? (
				<input type="hidden" name="account" value={account} />
			) : null}

			<fieldset className="flex flex-col gap-2">
				<legend className="micro-label mb-1.5">
					{t("pick")}
				</legend>
				<div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
					{catalog.map((bank) => {
						const already = linked.includes(bank.id)
						return (
							<label
								key={bank.id}
								className="press flex cursor-pointer items-start gap-2 rounded-tile border-2 border-ink bg-paper-50 p-3 text-xs font-bold has-[:checked]:bg-honey has-[:disabled]:cursor-default has-[:disabled]:opacity-70 has-[:focus-visible]:outline"
							>
								<input
									type="checkbox"
									name={
										already ? undefined : "bank"
									}
									value={bank.id}
									defaultChecked={
										already ||
										bank.id === suggested
									}
									disabled={already}
									className="mt-0.5 accent-ink"
								/>
								<span>
									{bank.name}
									{already ? (
										<span className="block font-normal text-ink-700">
											{t("already")}
										</span>
									) : null}
								</span>
							</label>
						)
					})}
				</div>
			</fieldset>

			<p className="text-xs text-ink-700">{t("missing")}</p>

			<FormError messageKey={state.error} />
			<div className="flex justify-end">
				<SubmitButton>{t("submit")} →</SubmitButton>
			</div>
		</form>
	)
}
