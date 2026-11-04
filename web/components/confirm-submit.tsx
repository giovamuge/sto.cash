"use client"

import { useState } from "react"
import { SubmitButton } from "@/components/submit-button"

import { Button, type ButtonProps } from "@/components/ui/button"

/**
 * A destructive action asked twice, inline. A browser confirm() would block
 * the page and look like a phishing prompt; this keeps the question where the
 * button was, and "no" is the easier target.
 */
export function ConfirmSubmit({
	action,
	fields,
	label,
	confirm,
	keep,
	size = "sm",
}: {
	action: (formData: FormData) => Promise<void>
	fields: Record<string, string>
	label: string
	confirm: string
	keep: string
	size?: ButtonProps["size"]
}) {
	const [asking, setAsking] = useState(false)

	if (!asking) {
		return (
			<Button
				type="button"
				variant="ghost"
				size={size}
				onClick={() => setAsking(true)}
			>
				{label}
			</Button>
		)
	}

	return (
		<form
			action={action}
			className="anim-pop flex flex-wrap items-center gap-2"
		>
			{Object.entries(fields).map(([name, value]) => (
				<input
					key={name}
					type="hidden"
					name={name}
					value={value}
				/>
			))}
			<span className="text-xs font-bold">{confirm}</span>
			<Button
				type="button"
				variant="outline"
				size={size}
				onClick={() => setAsking(false)}
			>
				{keep}
			</Button>
			<SubmitButton variant="danger" size={size}>
				{label}
			</SubmitButton>
		</form>
	)
}
