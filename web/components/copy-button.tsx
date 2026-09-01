"use client"

import { useState } from "react"

import { Button, type ButtonProps } from "@/components/ui/button"

/**
 * One of the very few client components in the app: copying to the clipboard
 * genuinely needs the browser. Everything else renders on the server.
 *
 * The confirmation is the label itself rather than a toast — the button is
 * already where the eye is, and a message that appears elsewhere makes the
 * reader look away from the thing they just copied.
 */
export function CopyButton({
	value,
	label,
	copiedLabel,
	variant = "outline",
	size = "sm",
	className,
}: {
	value: string
	label: string
	copiedLabel: string
	variant?: ButtonProps["variant"]
	size?: ButtonProps["size"]
	className?: string
}) {
	const [copied, setCopied] = useState(false)

	async function copy() {
		try {
			await navigator.clipboard.writeText(value)
			setCopied(true)
			setTimeout(() => setCopied(false), 2000)
		} catch {
			// Clipboard access can be refused (insecure origin, permissions).
			// The value is on screen and selectable, so there is nothing to
			// recover from — just do not claim it was copied.
		}
	}

	return (
		<Button
			type="button"
			variant={variant}
			size={size}
			onClick={copy}
			className={className}
		>
			{copied ? `✓ ${copiedLabel}` : label}
		</Button>
	)
}
