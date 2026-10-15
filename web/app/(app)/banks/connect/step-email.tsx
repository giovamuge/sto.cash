"use client"

import { useActionState, useState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	connectMailboxAction,
	type ConnectState,
} from "@/app/(app)/banks/connect/actions"
import { DirectForm } from "@/app/(app)/banks/connect/direct-form"
import { Button } from "@/components/ui/button"
import { Field, FormError, Input } from "@/components/ui/field"
import type { ConnectedMailbox } from "@/lib/api/types"

const PROVIDERS = ["Gmail", "Sieve", "Manual"] as const

/**
 * Which inbox receives the bank's mail. A mailbox already connected is one tap
 * away, so a second bank never re-types an address — and never repeats
 * Google's verification, which belongs to the mailbox.
 */
export function StepEmail({
	mailboxes,
	account,
	selfHosted,
	gmail,
}: {
	mailboxes: readonly ConnectedMailbox[]
	account?: string
	selfHosted: boolean
	gmail?: string
}) {
	const t = useTranslations("connect.email")
	const [state, action] = useActionState<ConnectState, FormData>(
		connectMailboxAction,
		{},
	)
	const suffix = account ? `&account=${account}` : ""
	const [method, setMethod] = useState<"forward" | "direct">(
		gmail ? "direct" : "forward",
	)

	return (
		<div className="flex flex-col gap-5 p-4 sm:p-6">
			{mailboxes.length > 0 ? (
				<div className="flex flex-col gap-2">
					<span className="micro-label">
						{t("existing")}
					</span>
					{mailboxes.map((mailbox) => (
						<a
							key={mailbox.id}
							href={`/banks/connect?mailbox=${mailbox.id}${suffix}`}
							className="press flex items-center justify-between rounded-[14px] border-2 border-ink bg-paper-50 p-3 text-sm font-bold no-underline hover:bg-honey"
						>
							<span className="truncate">
								{mailbox.address}
							</span>
							<span aria-hidden="true">→</span>
						</a>
					))}
				</div>
			) : null}

			<fieldset className="flex flex-col gap-2">
				<legend className="micro-label mb-1.5">
					{t("method")}
				</legend>
				<div className="grid gap-2 sm:grid-cols-2">
					{(["forward", "direct"] as const).map(
						(option) => (
							<label
								key={option}
								className="press flex cursor-pointer flex-col rounded-[14px] border-2 border-ink bg-paper-50 p-3 has-[:checked]:bg-honey"
							>
								<input
									type="radio"
									name="method"
									value={option}
									checked={method === option}
									onChange={() => setMethod(option)}
									className="sr-only"
								/>
								<span className="text-sm font-bold">
									{t(`methods.${option}.name`)}
								</span>
								<span className="text-[11px] text-ink-700">
									{t(`methods.${option}.hint`)}
								</span>
							</label>
						),
					)}
				</div>
			</fieldset>

			{method === "direct" ? (
				<DirectForm account={account} returned={gmail} />
			) : (
				<form action={action} className="flex flex-col gap-4">
					{account ? (
						<input
							type="hidden"
							name="account"
							value={account}
						/>
					) : null}

					<Field
						label={t("address")}
						hint={t("addressHint")}
						htmlFor="address"
					>
						<Input
							id="address"
							name="address"
							type="email"
							placeholder="mario.rossi@gmail.com"
							autoComplete="email"
							autoFocus={mailboxes.length === 0}
							required
						/>
					</Field>

					{selfHosted ? (
						<input
							type="hidden"
							name="provider"
							value="Manual"
						/>
					) : (
						<fieldset className="flex flex-col gap-2">
							<legend className="micro-label mb-1.5">
								{t("provider")}
							</legend>
							{PROVIDERS.map((provider, index) => (
								<label
									key={provider}
									className="press flex cursor-pointer flex-col rounded-[14px] border-2 border-ink bg-paper-50 p-3 has-[:checked]:bg-honey"
								>
									<input
										type="radio"
										name="provider"
										value={provider}
										defaultChecked={index === 0}
										className="sr-only"
									/>
									<span className="text-sm font-bold">
										{t(
											`providers.${provider}.name`,
										)}
									</span>
									<span className="text-[11px] text-ink-700">
										{t(
											`providers.${provider}.hint`,
										)}
									</span>
								</label>
							))}
						</fieldset>
					)}

					<FormError messageKey={state.error} />
					<div className="flex justify-end">
						<Submit label={t("submit")} />
					</div>
				</form>
			)}
		</div>
	)
}

export function Submit({ label }: { label: string }) {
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
