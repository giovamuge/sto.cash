import * as React from "react"
import { useTranslations } from "next-intl"

import { cn } from "@/lib/cn"

const CONTROL =
	"w-full rounded-tile border-2 border-ink bg-paper-100 px-2.5 py-2 text-base outline-none sm:text-body transition-shadow duration-100 focus:ring-2 focus:ring-ink disabled:opacity-50"

export function Input({
	className,
	...props
}: React.ComponentProps<"input">) {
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
 * id, and when the control is the direct child the hint and the error are wired
 * to it through aria-describedby (and the error through aria-invalid), so
 * screen readers announce them. A control nested deeper (beside a currency
 * picker, say) passes those attributes itself, using `fieldErrorId`.
 *
 * The label is the design's uppercase micro-caption: it sits above every field
 * at 10px, which is what keeps a three-column form readable at this density.
 */
export function Field({
	label,
	hint,
	htmlFor,
	optional,
	error,
	className,
	children,
}: {
	label: string
	hint?: string
	htmlFor: string
	optional?: string
	/** What is wrong with this field, already a sentence. */
	error?: string
	className?: string
	children: React.ReactNode
}) {
	const hintId = hint ? `${htmlFor}-hint` : undefined
	const errorId = error ? fieldErrorId(htmlFor) : undefined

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
			{describe(children, htmlFor, hintId, errorId)}
			{error ? (
				<p
					id={errorId}
					className="text-xs font-bold text-ember-600"
				>
					{error}
				</p>
			) : null}
			{hint ? (
				<p id={hintId} className="text-xs text-ink-600">
					{hint}
				</p>
			) : null}
		</div>
	)
}

/** The id of a field's error line, for a control `Field` cannot reach. */
export function fieldErrorId(htmlFor: string) {
	return `${htmlFor}-error`
}

function describe(
	children: React.ReactNode,
	id: string,
	hintId: string | undefined,
	errorId: string | undefined,
) {
	const describedBy = [errorId, hintId].filter(Boolean).join(" ")
	if (
		!describedBy ||
		!React.isValidElement<{
			id?: string
			"aria-describedby"?: string
		}>(children) ||
		children.props.id !== id ||
		children.props["aria-describedby"]
	) {
		return children
	}

	return React.cloneElement(children, {
		"aria-describedby": describedBy,
		...(errorId ? { "aria-invalid": true } : {}),
	})
}

/**
 * The one place an action's error becomes a sentence.
 *
 * It takes a message *key*, not text, and resolves it from the root of the
 * catalogue. That is what makes "an action error is an absolute key" a rule
 * with one enforcement point rather than a convention each form re-implements:
 * a form translating with its own namespaced `t` turns `common.genericError`
 * into `payments.common.genericError`, which next-intl renders verbatim — the
 * user reads the key instead of the message, and nothing fails loudly.
 */
export function FormError({
	messageKey,
}: {
	messageKey?: string | null
}) {
	const t = useTranslations()

	if (!messageKey) {
		return null
	}

	return (
		<p
			role="alert"
			className="anim-pop rounded-tile border-2 border-ember-600 bg-ember-600/10 px-3 py-2 text-xs font-bold text-ember-600"
		>
			{t(messageKey)}
		</p>
	)
}

/**
 * Confirmation that a write landed, in the affirmative colour, announced to
 * screen readers. Renders nothing without content, so a form can always mount
 * it and pass the message only once there is one.
 */
export function FormSuccess({
	children,
}: {
	children?: React.ReactNode
}) {
	if (!children) {
		return null
	}

	return (
		<p
			role="status"
			className="anim-pop rounded-tile border-2 border-moss bg-moss/15 px-3 py-2 text-xs font-bold text-moss"
		>
			{children}
		</p>
	)
}
