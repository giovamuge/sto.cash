import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * A plain bordered panel, for surfaces outside the console — the sign-in and
 * sign-up pages, which are a single centred form rather than an operation.
 *
 * The console itself uses `Section`, which names the endpoint it drives; using
 * that here would give an unlabelled strip above a password field.
 */
export function Card({
	className,
	...props
}: React.HTMLAttributes<HTMLDivElement>) {
	return (
		<div
			className={cn(
				"rounded-section border-2 border-ink bg-paper-50 p-5",
				className,
			)}
			{...props}
		/>
	)
}
