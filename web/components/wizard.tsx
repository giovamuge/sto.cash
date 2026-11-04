"use client"

import { useRef, useState } from "react"

import { cn } from "@/lib/cn"

/**
 * The step logic of a form asked one question at a time.
 *
 * Every field lives in one `<form>` and the steps only hide each other, so
 * going back never loses what was typed and the whole thing is submitted at
 * once. What this adds is the part every such form needs and none should
 * get wrong: Enter moves forward instead of submitting half a form, and the
 * control that sent the user to another step — hidden with its step — does
 * not leave focus on the body.
 */
export function useSteps(last: number) {
	const [step, setStep] = useState(0)
	const form = useRef<HTMLFormElement>(null)

	/**
	 * Moves to a step and puts focus where it belongs: `focus` names the
	 * control, else the step's first field. Done after the step is revealed,
	 * so the control can take it.
	 */
	function goTo(
		index: number,
		focus?: () => HTMLElement | null | undefined,
	) {
		setStep(index)
		requestAnimationFrame(() =>
			(
				focus?.() ??
				form.current?.querySelector<HTMLElement>(
					`[data-step="${index}"] :is(input:not([type="hidden"]), select, textarea)`,
				)
			)?.focus(),
		)
	}

	/**
	 * Whether the current step's own fields are valid; when one is not, says
	 * which. A required field on a step the user has left is hidden, and a
	 * browser cannot show its message there: the form would refuse to submit
	 * and say nothing. So a step is checked before it is left.
	 */
	function currentStepValid() {
		const invalid = form.current?.querySelector<HTMLInputElement>(
			`[data-step="${step}"] :invalid`,
		)
		if (invalid) {
			invalid.reportValidity()
			return false
		}
		return true
	}

	return {
		step,
		last,
		/** Attach to the `<form>`. */
		form,
		goTo,
		currentStepValid,
		/** Pass as the form's `onKeyDown`: Enter in a field asks for the next step. */
		advanceOnEnter(
			event: React.KeyboardEvent,
			advance: () => void,
		) {
			if (
				step < last &&
				event.key === "Enter" &&
				event.target instanceof HTMLInputElement
			) {
				event.preventDefault()
				advance()
			}
		},
	}
}

/** One step's fields: shown while it is the current step, hidden otherwise. */
export function StepPanel({
	step,
	index,
	always = false,
	as: Component = "div",
	className,
	children,
}: {
	/** The current step, from `useSteps`. */
	step: number
	index: number
	/** Shown whatever the step: the same form, once it is not a guided one. */
	always?: boolean
	as?: "div" | "fieldset"
	className?: string
	children: React.ReactNode
}) {
	return (
		<Component
			data-step={index}
			className={cn(
				"flex flex-col p-4 sm:p-6",
				!always && step !== index && "hidden",
				className,
			)}
		>
			{children}
		</Component>
	)
}
