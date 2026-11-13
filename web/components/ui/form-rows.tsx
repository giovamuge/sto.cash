import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * The rows of a settings-style section: a label column on the left, the value
 * or control on the right, rows divided by a hairline. A sub-title opens each
 * group. They live inside one white `Section`, never in panels of their own.
 */

/** A bold underlined text action: "Copia", "Gestisci", "+ Nuova chiave". */
export const textActionClasses =
	"cursor-pointer border-0 bg-transparent p-0 text-meta font-bold text-ink underline decoration-2 underline-offset-[3px] hover:text-ink-700"

/** The same, in the destructive colour and without the underline. */
export const dangerActionClasses =
	"cursor-pointer border-0 bg-transparent p-0 text-meta font-bold text-ember no-underline hover:text-ember-600"

/** A group's sub-title, with an optional action at its right. */
export function FormGroup({
	title,
	aside,
	first = false,
	children,
}: {
	title: string
	aside?: React.ReactNode
	first?: boolean
	children?: React.ReactNode
}) {
	const id = React.useId()

	return (
		<div role="group" aria-labelledby={id}>
			<div
				className={cn(
					"flex flex-wrap items-baseline justify-between gap-3 pb-2",
					first ? "pt-3.5" : "pt-5.5",
				)}
			>
				<h2 id={id} className="text-title font-bold">
					{title}
				</h2>
				{aside}
			</div>
			{children}
		</div>
	)
}

/** One row: the label at the left (a real `<label>` when it names a control). */
export function FormRow({
	label,
	htmlFor,
	wide = false,
	hint,
	hintId,
	error,
	errorId,
	className,
	children,
}: {
	label: React.ReactNode
	htmlFor?: string
	/** A sentence rather than a name: takes the free width. */
	wide?: boolean
	/** Help under the control, wired by the caller with `hintId`. */
	hint?: React.ReactNode
	hintId?: string
	error?: React.ReactNode
	errorId?: string
	className?: string
	children: React.ReactNode
}) {
	const Label = htmlFor ? "label" : "span"

	return (
		<div
			className={cn(
				"flex flex-wrap items-center gap-x-3 gap-y-1.5 border-t-1.5 border-paper-300 py-2",
				className,
			)}
		>
			<Label
				{...(htmlFor ? { htmlFor } : {})}
				className={cn(
					"text-meta text-ink-600",
					wide
						? "min-w-0 flex-1 basis-60"
						: "sm:flex-[0_0_150px]",
				)}
			>
				{label}
			</Label>
			{children}
			{error ? (
				<p
					id={errorId}
					className="basis-full text-meta font-bold text-ember sm:pl-[162px]"
				>
					{error}
				</p>
			) : null}
			{hint ? (
				<div
					id={hintId}
					className="basis-full text-meta text-ink-600 sm:pl-[162px]"
				>
					{hint}
				</div>
			) : null}
		</div>
	)
}

/** The design's quiet input: filled, no visible border until focused. */
export const rowInputClasses =
	"min-w-0 flex-1 basis-52 rounded-row border-2 border-transparent bg-paper-150 px-2.5 py-1.5 text-base font-semibold outline-none transition-colors duration-100 sm:text-body focus:border-ink focus:bg-paper-50 aria-[invalid=true]:border-ember disabled:opacity-50"

/** A plain line under a group: a hint or an empty message. */
export function FormNote({
	children,
	className,
}: {
	children: React.ReactNode
	className?: string
}) {
	return (
		<p
			className={cn(
				"border-t-1.5 border-paper-300 py-2.5 text-meta text-ink-600",
				className,
			)}
		>
			{children}
		</p>
	)
}
