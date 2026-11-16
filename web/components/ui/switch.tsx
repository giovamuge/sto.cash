"use client"

import { useFormStatus } from "react-dom"

import { cn } from "@/lib/cn"

/**
 * An on/off setting as the design draws it: an ink-ruled track that turns moss
 * when on, with a white knob. It is a submit button, so it lives in a form
 * whose action flips the setting; the form's pending state dims it while the
 * request runs, and `locked` keeps a setting that cannot be turned off from
 * the screen on (it is still announced as a switch, and as disabled).
 */
export function Switch({
	checked,
	label,
	locked = false,
}: {
	checked: boolean
	label: string
	locked?: boolean
}) {
	const { pending } = useFormStatus()

	return (
		<button
			type="submit"
			role="switch"
			aria-checked={checked}
			aria-label={label}
			disabled={locked || pending}
			className={cn(
				"relative h-7 w-11 shrink-0 rounded-full border-2 border-ink p-0 transition-colors duration-150 disabled:cursor-default",
				checked ? "bg-moss" : "bg-paper-50",
				pending && "opacity-60",
			)}
		>
			<span
				aria-hidden="true"
				className={cn(
					"absolute top-0.75 h-4.5 w-4.5 rounded-full border-2 border-ink bg-paper-50 transition-[left] duration-150",
					checked ? "left-4.5" : "left-0.75",
				)}
			/>
		</button>
	)
}
