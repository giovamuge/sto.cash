import * as React from "react"

import { cn } from "@/lib/cn"

const CONTROL =
	"w-full rounded-xl border-2 border-ink bg-paper-100 px-2.5 py-2 text-[13px] outline-none transition-shadow duration-100 focus:ring-2 focus:ring-ink disabled:opacity-50"

export function Input({
	className,
	...props
}: React.InputHTMLAttributes<HTMLInputElement>) {
	return <input className={cn(CONTROL, className)} {...props} />
}

export function Textarea({
	className,
	...props
}: React.TextareaHTMLAttributes<HTMLTextAreaElement>) {
	return (
		<textarea
			className={cn(
				CONTROL,
				"resize-y p-2.5 font-mono text-xs leading-relaxed",
				className,
			)}
			{...props}
		/>
	)
}

export function Select({
	className,
	...props
}: React.SelectHTMLAttributes<HTMLSelectElement>) {
	return (
		<select
			className={cn(CONTROL, "font-bold", className)}
			{...props}
		/>
	)
}

/**
 * Label, control and help text as one unit. The label is tied to the control by
 * id rather than by wrapping, so screen readers announce the hint too.
 *
 * The label is the design's uppercase micro-caption: it sits above every field
 * at 10px, which is what keeps a three-column form readable at this density.
 */
export function Field({
	label,
	hint,
	htmlFor,
	optional,
	className,
	children,
}: {
	label: string
	hint?: string
	htmlFor: string
	optional?: string
	className?: string
	children: React.ReactNode
}) {
	const hintId = hint ? `${htmlFor}-hint` : undefined

	return (
		<div className={cn("flex flex-col gap-1.5", className)}>
			<label htmlFor={htmlFor} className="micro-label">
				{label}
				{optional ? (
					<span className="ml-1 normal-case text-paper-600">
						({optional})
					</span>
				) : null}
			</label>
			{children}
			{hint ? (
				<p id={hintId} className="text-[11px] text-ink-600">
					{hint}
				</p>
			) : null}
		</div>
	)
}

export function FormError({ message }: { message?: string | null }) {
	if (!message) {
		return null
	}

	return (
		<p
			role="alert"
			className="anim-pop rounded-xl border-2 border-ember-600 bg-ember-600/10 px-3 py-2 text-xs font-bold text-ember-600"
		>
			{message}
		</p>
	)
}

/** Confirmation that a write landed, in the affirmative colour. */
export function FormSuccess({
	message,
}: {
	message?: string | null
}) {
	if (!message) {
		return null
	}

	return (
		<p className="anim-pop rounded-xl border-2 border-moss bg-moss/15 px-3 py-2 text-xs font-bold text-moss">
			{message}
		</p>
	)
}
