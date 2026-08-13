"use client"

import { useActionState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import type { AuthState } from "@/app/(auth)/actions"
import { Button } from "@/components/ui/button"
import { FormError } from "@/components/ui/field"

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
		state: AuthState,
		formData: FormData,
	) => Promise<AuthState>
	submitLabel: string
	children: React.ReactNode
}) {
	const [state, formAction] = useActionState<AuthState, FormData>(
		action,
		{},
	)
	const t = useTranslations()

	return (
		<form action={formAction} className="space-y-4">
			{children}
			<FormError
				message={state.error ? t(state.error) : undefined}
			/>
			<SubmitButton label={submitLabel} />
		</form>
	)
}

function SubmitButton({ label }: { label: string }) {
	// useFormStatus reads the pending state of the enclosing form, which is
	// why this has to be its own component.
	const { pending } = useFormStatus()

	return (
		<Button type="submit" className="w-full" disabled={pending}>
			{label}
		</Button>
	)
}
