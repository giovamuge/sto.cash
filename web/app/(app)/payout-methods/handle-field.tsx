"use client"

import { useFormStatus } from "react-dom"

import { Button } from "@/components/ui/button"
import { Field, Input } from "@/components/ui/field"
import type { PayoutMethodKind } from "@/lib/payouts/method"

/**
 * PayPal and Satispay each need exactly one value, and both accept it as a
 * full profile URL or a bare handle — the API reduces either to a handle, so
 * the field does not police the difference.
 */
export function HandleField({
	kind,
	name,
	label,
	hint,
	placeholder,
}: {
	kind: PayoutMethodKind
	name: string
	label: string
	hint: string
	placeholder: string
}) {
	return (
		<Field label={label} hint={hint} htmlFor={kind}>
			<Input
				id={kind}
				name={name}
				placeholder={placeholder}
				autoComplete="off"
				spellCheck={false}
				required
			/>
		</Field>
	)
}

export function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button type="submit" className="w-full" disabled={pending}>
			{label}
		</Button>
	)
}
