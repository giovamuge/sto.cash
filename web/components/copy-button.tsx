"use client"

import { useState } from "react"

import { Button } from "@/components/ui/button"

/**
 * One of the very few client components in the app: copying to the clipboard
 * genuinely needs the browser. Everything else renders on the server.
 */
export function CopyButton({
	value,
	label,
	copiedLabel,
}: {
	value: string
	label: string
	copiedLabel: string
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
			variant="outline"
			size="sm"
			onClick={copy}
		>
			{copied ? copiedLabel : label}
		</Button>
	)
}
