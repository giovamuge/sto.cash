import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * The small pill the console uses for a choice among siblings — a ledger
 * filter, a repeat option, a payment method tab — and for a link that reads as
 * one. Ink fill marks the chosen one; there is no other affordance to read,
 * which is why the fill is total rather than a tint.
 *
 * It is a class string, not a component, because the element differs by use: a
 * `Link` for a filter, a `<label>` around a radio, a `<button>` for a tab. The
 * caller still owns the state attribute (`aria-current`, `aria-pressed`,
 * `checked`) that says the same thing to a screen reader.
 */
export function pillClasses({
	selected = false,
	className,
}: { selected?: boolean; className?: string } = {}) {
	return cn(
		"rounded-tile border-2 px-3 py-1.5 text-meta font-bold no-underline transition-colors duration-100 hover:text-ink",
		selected
			? "border-ink bg-paper-50 text-ink"
			: "border-transparent bg-paper-200 text-ink-700 hover:border-ink",
		className,
	)
}

/**
 * The track a row of pills sits in: a segmented control. Wrap the pills in an
 * element carrying these classes; the chosen pill is the white one.
 */
export function segmentedClasses(className?: string) {
	return cn(
		"inline-flex flex-wrap gap-1 rounded-tile border-2 border-ink bg-paper-200 p-1",
		className,
	)
}

/** A honey label beside a name: "default", a due date. */
export function Tag({
	children,
	className,
}: {
	children: React.ReactNode
	className?: string
}) {
	return (
		<span
			className={cn(
				"rounded-full border-2 border-ink bg-honey px-2 py-0.5 text-meta font-bold text-ink",
				className,
			)}
		>
			{children}
		</span>
	)
}
