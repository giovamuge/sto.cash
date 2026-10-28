"use client"

import { useFormStatus } from "react-dom"

import { Button, type ButtonProps } from "@/components/ui/button"
import { cn } from "@/lib/cn"

/**
 * The submit button of every form: disabled and pulsing while the action is in
 * flight, so a slow request is visibly running and cannot be sent twice.
 *
 * useFormStatus reads the enclosing <form>, which is why this is its own client
 * component — and why a Server Component form can use it too.
 */
export function SubmitButton({
	disabled,
	className,
	...props
}: Omit<ButtonProps, "type">) {
	const { pending } = useFormStatus()

	return (
		<Button
			type="submit"
			disabled={pending || disabled}
			aria-busy={pending || undefined}
			className={cn(pending && "anim-busy", className)}
			{...props}
		/>
	)
}
