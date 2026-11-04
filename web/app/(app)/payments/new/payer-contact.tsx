"use client"

import { useState } from "react"
import { useTranslations } from "next-intl"

import { Field, Input } from "@/components/ui/field"

/**
 * The payer's address, and whether StoCash may use it. Reminders are on by
 * default once an address is typed — that is why someone types one — and the
 * hint says exactly what will be sent, so nobody is surprised on the payer's
 * behalf.
 */
export function PayerContact({
	hasDueDate,
}: {
	hasDueDate: boolean
}) {
	const t = useTranslations("request")
	const common = useTranslations("common")
	const [email, setEmail] = useState("")

	return (
		<div className="flex flex-col gap-2">
			<Field
				label={t("payerEmail")}
				htmlFor="payerEmail"
				optional={common("optional")}
			>
				<Input
					id="payerEmail"
					name="payerEmail"
					type="email"
					inputMode="email"
					autoComplete="off"
					placeholder={t("payerEmailPlaceholder")}
					value={email}
					onChange={(event) => setEmail(event.target.value)}
				/>
			</Field>
			{email.trim().length > 0 ? (
				<label className="anim-pop flex items-start gap-2 rounded-tile bg-paper-200 p-2.5 text-xs">
					<input
						type="checkbox"
						name="reminders"
						defaultChecked
						className="mt-0.5 h-4 w-4 accent-ink"
					/>
					<span>
						<span className="block font-bold">
							{t("reminders")}
						</span>
						{hasDueDate
							? t("remindersHintDue")
							: t("remindersHint")}
					</span>
				</label>
			) : (
				<p className="text-xs text-ink-600">
					{t("payerEmailHint")}
				</p>
			)}
		</div>
	)
}
