"use client"

import { useActionState, type ReactNode } from "react"

import { FormError } from "@/components/ui/field"
import type { FormState } from "@/lib/form"

/** A row action: what it reports on failure, nothing on success. */
export type RowAction = (
	formData: FormData,
) => Promise<FormState | void>

/**
 * The form of an action on one row (confirm, revoke, delete, remove). It
 * reports a failure beside the button through useActionState, instead of
 * throwing to the error boundary or carrying on as if it had worked.
 *
 * It stays a thin shell so a Server Component can render the button inside.
 */
export function ActionForm({
	action,
	className,
	children,
}: {
	action: RowAction
	className?: string
	children: ReactNode
}) {
	const [state, run] = useRowAction(action)

	return (
		<form action={run} className={className}>
			{children}
			<FormError messageKey={state.error} />
		</form>
	)
}

export function useRowAction(action: RowAction) {
	return useActionState<FormState, FormData>(
		async (_previous, formData) => (await action(formData)) ?? {},
		{},
	)
}
