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
				"rounded-section border-3 border-ink bg-paper-50 p-5",
				className,
			)}
			{...props}
		/>
	)
}

export function CardTitle({
	className,
	...props
}: React.HTMLAttributes<HTMLHeadingElement>) {
	return (
		<h2
			className={cn("text-callout font-bold", className)}
			{...props}
		/>
	)
}
