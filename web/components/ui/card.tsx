import * as React from "react"

import { cn } from "@/lib/cn"

export function Card({
	className,
	...props
}: React.HTMLAttributes<HTMLDivElement>) {
	return (
		<div
			className={cn("card-nbrtlsm p-5", className)}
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
			className={cn("text-lg font-extrabold", className)}
			{...props}
		/>
	)
}

/** A headline number with its label — the dashboard's whole vocabulary. */
export function Stat({
	label,
	value,
	href,
}: {
	label: string
	value: number | string
	href?: string
}) {
	const body = (
		<>
			<div className="text-3xl font-extrabold tabular-nums">
				{value}
			</div>
			<div className="mt-1 text-sm font-semibold text-neutral-700">
				{label}
			</div>
		</>
	)

	return href ? (
		<a href={href} className="card-nbrtlsm block p-5 tap-nbrtlsm">
			{body}
		</a>
	) : (
		<div className="card-nbrtlsm p-5">{body}</div>
	)
}
