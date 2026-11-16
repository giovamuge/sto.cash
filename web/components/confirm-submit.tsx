"use client"

import { useId, useRef, useState } from "react"
import {
	useRowAction,
	type RowAction,
} from "@/components/action-form"
import { SubmitButton } from "@/components/submit-button"
import { FormError } from "@/components/ui/field"

import { Button, type ButtonProps } from "@/components/ui/button"

/**
 * A destructive action asked twice, inline. A browser confirm() would block
 * the page and look like a phishing prompt; this keeps the question where the
 * button was, and "no" is the easier target.
 *
 * The button that was pressed is replaced by the question, so focus is moved
 * on purpose: to "keep" when it is asked (the safe answer, which is described
 * by the question), and back to the button when it is declined.
 *
 * `accessibleLabel` names what is removed ("Remove Intesa") where several of
 * these sit in one list and would otherwise all read the same.
 */
export function ConfirmSubmit({
	action,
	fields,
	label,
	accessibleLabel,
	confirm,
	keep,
	size = "sm",
	triggerClassName,
}: {
	action: RowAction
	fields: Record<string, string>
	label: string
	accessibleLabel?: string
	confirm: string
	keep: string
	size?: ButtonProps["size"]
	/** Extra classes for the button that asks, e.g. red text for a removal. */
	triggerClassName?: string
}) {
	const [asking, setAsking] = useState(false)
	const [state, run] = useRowAction(action)
	const questionId = useId()
	const trigger = useRef<HTMLButtonElement>(null)
	const keepButton = useRef<HTMLButtonElement>(null)

	function ask() {
		setAsking(true)
		requestAnimationFrame(() => keepButton.current?.focus())
	}

	function decline() {
		setAsking(false)
		requestAnimationFrame(() => trigger.current?.focus())
	}

	if (!asking) {
		return (
			<Button
				ref={trigger}
				type="button"
				variant="ghost"
				size={size}
				aria-label={accessibleLabel}
				className={triggerClassName}
				onClick={ask}
			>
				{label}
			</Button>
		)
	}

	return (
		<form
			action={run}
			className="anim-pop flex flex-wrap items-center gap-2"
		>
			{Object.entries(fields).map(([name, value]) => (
				<input
					key={name}
					type="hidden"
					name={name}
					value={value}
				/>
			))}
			<span id={questionId} className="text-xs font-bold">
				{confirm}
			</span>
			<Button
				ref={keepButton}
				type="button"
				variant="outline"
				size={size}
				aria-describedby={questionId}
				onClick={decline}
			>
				{keep}
			</Button>
			<SubmitButton
				variant="danger"
				size={size}
				aria-label={accessibleLabel}
			>
				{label}
			</SubmitButton>
			<FormError messageKey={state.error} />
		</form>
	)
}
