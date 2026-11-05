import * as React from "react"
import { useTranslations } from "next-intl"

import { cn } from "@/lib/cn"

const CONTROL =
	"w-full rounded-tile border-2 border-paper-400 bg-paper-150 px-3 py-2.5 text-base outline-none transition-colors duration-100 sm:text-lead focus:border-ink focus:bg-paper-50 aria-[invalid=true]:border-ember disabled:opacity-50"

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
				"resize-y p-3 font-mono text-meta leading-relaxed",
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
 * The label is a 13px semibold caption above the control.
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
					<span className="ml-1 font-normal text-paper-600">
						({optional})
					</span>
				) : null}
			</label>
			{describe(children, htmlFor, hintId, errorId)}
			{error ? (
				<p
					id={errorId}
					className="text-meta font-bold text-ember"
				>
					{error}
				</p>
			) : null}
			{hint ? (
				<p id={hintId} className="text-meta text-ink-600">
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
			className="anim-pop rounded-tile border-2 border-ember bg-paper-50 px-3 py-2 text-meta font-bold text-ember"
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
			className="anim-pop rounded-tile border-2 border-moss bg-paper-50 px-3 py-2 text-meta font-bold text-moss-700"
		>
			{children}
		</p>
	)
}
