"use client"

import { useState } from "react"
import { useTranslations } from "next-intl"

import { Field, Input } from "@/components/ui/field"
import { handleLink } from "@/lib/pay/links"
import { handleFromInput } from "@/lib/payouts/detect"
import type { PayoutMethodKind } from "@/lib/payouts/method"

export const HANDLE_FIELD = {
	paypal: "payPalHandle",
	revolut: "revolutHandle",
	satispay: "satispayHandle",
} as const

/**
 * One field for a handle, whatever form it is pasted in, with the link it will
 * produce shown underneath — and openable, so the user can check it lands on
 * their own profile before a payer ever does.
 */
export function HandleField({
	kind,
	initial,
}: {
	kind: Exclude<PayoutMethodKind, "iban">
	initial: string
}) {
	const t = useTranslations("payoutMethods")
	const [value, setValue] = useState(initial)
	const handle = handleFromInput(value)
	const link = handle ? handleLink(kind, handle) : null

	return (
		<Field
			label={t(`${kind}Handle`)}
			hint={t(`${kind}HandleHint`)}
			htmlFor={`handle-${kind}`}
		>
			<Input
				id={`handle-${kind}`}
				name={HANDLE_FIELD[kind]}
				value={value}
				onChange={(event) => setValue(event.target.value)}
				placeholder={t(`${kind}Placeholder`)}
				autoComplete="off"
				autoCapitalize="none"
				spellCheck={false}
				autoFocus
				required
			/>
			{link ? (
				<a
					href={link}
					target="_blank"
					rel="noreferrer noopener"
					className="w-fit font-mono text-meta font-bold text-moss-700"
				>
					✓ {link.replace(/^https:\/\/(www\.)?/, "")} ↗
				</a>
			) : null}
		</Field>
	)
}
