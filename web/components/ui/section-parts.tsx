import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * What goes inside a Section's body. Each is a pattern the console writes on
 * nearly every page, so each is written once: the rows of a list, the dashed
 * strip or footnote under it, the box a hint sits in, and what a list says
 * when it is empty.
 */

/**
 * One row of a list inside a section: ruled underneath, the last one not.
 * The layout of the row itself (flex, grid, gaps) is the caller's; padding
 * defaults to the common one and is overridden where a row is denser.
 */
export function SectionRow({
	as: Component = "div",
	interactive = false,
	className,
	...props
}: React.HTMLAttributes<HTMLElement> & {
	as?: React.ElementType
	/** A row that is a link: it greys on hover. */
	interactive?: boolean
}) {
	return (
		<Component
			className={cn(
				"border-b-1.5 border-paper-300 px-4 py-3.5 last:border-b-0",
				interactive && "no-underline hover:bg-paper-100",
				className,
			)}
			{...props}
		/>
	)
}

/**
 * Set off from the body above by a dashed rule. By default a footnote — the
 * sentence that says what the section does not show; `inset` makes it a
 * tinted strip for the section's actions or details.
 */
export function SectionNote({
	as: Component = "p",
	inset = false,
	className,
	...props
}: React.HTMLAttributes<HTMLElement> & {
	as?: React.ElementType
	inset?: boolean
}) {
	return (
		<Component
			className={cn(
				"border-t-1.5 border-paper-300",
				inset
					? "bg-paper-100 p-4"
					: "px-4 py-2.5 text-meta text-ink-700",
				className,
			)}
			{...props}
		/>
	)
}

/** A hint or a quiet instruction in a dashed box, away from the section's rules. */
export function NoteBox({
	as: Component = "div",
	className,
	...props
}: React.HTMLAttributes<HTMLElement> & { as?: React.ElementType }) {
	return (
		<Component
			className={cn(
				"rounded-tile border-2 border-dashed border-paper-400 bg-paper-150 p-3",
				className,
			)}
			{...props}
		/>
	)
}

/**
 * A list with nothing in it, saying so and — where there is one — offering
 * the next action. `compact` is for a list that is only a part of its section.
 */
export function EmptyState({
	action,
	compact = false,
	className,
	children,
}: {
	/** The next step: a link or button. */
	action?: React.ReactNode
	compact?: boolean
	className?: string
	children: React.ReactNode
}) {
	return (
		<div
			className={cn(
				"flex flex-col items-center gap-3 px-4 text-center",
				compact ? "py-6" : "py-10",
				className,
			)}
		>
			<p className="text-meta text-ink-600">{children}</p>
			{action}
		</div>
	)
}

/**
 * The 34px tile at the start of a list row: a 2px ink rim, a 9px radius and a
 * coloured fill. `tone` picks the fill; the glyph or initial goes inside and
 * is decoration, so it is hidden from assistive technology.
 */
const ICON_TONE = {
	honey: "bg-honey",
	moss: "bg-moss",
	violet: "bg-violet",
	tangerine: "bg-tangerine",
	paper: "bg-paper-200",
} as const

export function RowIcon({
	tone = "honey",
	className,
	children,
}: {
	tone?: keyof typeof ICON_TONE
	className?: string
	children?: React.ReactNode
}) {
	return (
		<span
			aria-hidden="true"
			className={cn(
				"flex h-8.5 w-8.5 shrink-0 items-center justify-center rounded-row border-2 border-ink text-meta font-bold text-ink",
				ICON_TONE[tone],
				className,
			)}
		>
			{children}
		</span>
	)
}

/**
 * A fact about the thing a page is about — a label and its value — for use
 * inside a `<dl>`. `mono` is for values read character by character.
 */
export function Detail({
	label,
	mono = false,
	children,
}: {
	label: string
	mono?: boolean
	children: React.ReactNode
}) {
	return (
		<div>
			<dt className="micro-label">{label}</dt>
			<dd
				className={
					mono
						? "mt-0.5 break-all font-mono text-body"
						: "mt-0.5 break-words text-body"
				}
			>
				{children}
			</dd>
		</div>
	)
}
