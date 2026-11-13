import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * One line of the account page, ruled above like the design's rows: a grey
 * label, the value, and at the far end an action (a copy link, a switch).
 * The same row serves a fact (`label` + value) and a setting (`title` + hint
 * + switch).
 */
export function DataRow({
	label,
	mono = false,
	action,
	children,
}: {
	label: string
	mono?: boolean
	action?: React.ReactNode
	children: React.ReactNode
}) {
	return (
		<div className="flex items-center gap-3 border-t-1.5 border-paper-300 py-2.5">
			<span className="w-28 shrink-0 text-meta text-ink-600">
				{label}
			</span>
			<span
				className={cn(
					"min-w-0 flex-1 truncate text-meta font-semibold",
					mono && "font-mono",
				)}
			>
				{children}
			</span>
			{action}
		</div>
	)
}

export function SettingRow({
	title,
	hint,
	children,
}: {
	title: string
	hint: string
	children: React.ReactNode
}) {
	return (
		<div className="flex items-center gap-3 border-t-1.5 border-paper-300 py-2.5">
			<div className="min-w-0 flex-1">
				<p className="font-semibold">{title}</p>
				<p className="text-meta text-ink-600">{hint}</p>
			</div>
			{children}
		</div>
	)
}
