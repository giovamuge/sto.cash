"use client"

import { useActionState, useEffect, useRef } from "react"

import { SubmitButton } from "@/components/submit-button"
import { FormError } from "@/components/ui/field"
import type { FormState } from "@/lib/form"

/** The events React's change handling hears from a text field. */
const EDITS = ["input", "change"]

/**
 * Wraps a credential form around a Server Action.
 *
 * The action returns a *message key*, not a sentence, so the translation
 * happens here where the user's locale is known. That keeps every error string
 * out of the server module and out of the client bundle at the same time.
 */
export function AuthForm({
	action,
	submitLabel,
	children,
}: {
	action: (
		state: FormState,
		formData: FormData,
	) => Promise<FormState>
	submitLabel: string
	children: React.ReactNode
}) {
	const [state, formAction] = useActionState<FormState, FormData>(
		action,
		{},
	)
	const form = useRef<HTMLFormElement>(null)

	// React 19 answers every `input` and `change` event by rewriting the
	// field's name and type (blank the name, set the type, restore the
	// name), controlled or not. Browsers read a password field changing its
	// name as a new credential form, so they offered to save the password at
	// every keystroke. Nothing here listens for changes — the action reads the
	// form on submit — so the events can stop before they reach React.
	useEffect(() => {
		const element = form.current
		const stop = (event: Event) => event.stopPropagation()
		for (const type of EDITS) {
			element?.addEventListener(type, stop)
		}
		return () => {
			for (const type of EDITS) {
				element?.removeEventListener(type, stop)
			}
		}
	}, [])

	return (
		<form
			ref={form}
			action={formAction}
			className="flex flex-col gap-3.5"
		>
			{children}
			<FormError messageKey={state.error} />
			<SubmitButton size="lg" className="w-full">
				{submitLabel}
			</SubmitButton>
		</form>
	)
}
