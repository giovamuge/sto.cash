"use client"

import { useState } from "react"

import { textActionClasses } from "@/components/ui/form-rows"
import { cn } from "@/lib/cn"

/**
 * "Copia" as an underlined text action, for the rows of a settings section.
 * The confirmation replaces the label and is announced through a status region.
 */
export function CopyText({
	value,
	label,
	copiedLabel,
	accessibleLabel,
	className,
}: {
	value: string
	label: string
	copiedLabel: string
	accessibleLabel?: string
	className?: string
}) {
	const [copied, setCopied] = useState(false)

	async function copy() {
		try {
			await navigator.clipboard.writeText(value)
			setCopied(true)
			setTimeout(() => setCopied(false), 2000)
		} catch {
			// The value is on screen and selectable; claim nothing.
		}
	}

	return (
		<>
			<button
				type="button"
				onClick={copy}
				aria-label={accessibleLabel}
				className={cn(textActionClasses, className)}
			>
				{copied ? `✓ ${copiedLabel}` : label}
			</button>
			<span role="status" className="sr-only">
				{copied ? copiedLabel : ""}
			</span>
		</>
	)
}
