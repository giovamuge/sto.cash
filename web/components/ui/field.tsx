import * as React from "react"

import { cn } from "@/lib/cn"

export function Input({
	className,
	...props
}: React.InputHTMLAttributes<HTMLInputElement>) {
	return (
		<input
			className={cn(
				"h-10 w-full border-2 border-black bg-white px-3 text-sm shadow-nbrtlsm-sm outline-none placeholder:text-neutral-400 focus:ring-2 focus:ring-black disabled:opacity-50",
				className,
			)}
			{...props}
		/>
	)
}

export function Textarea({
	className,
	...props
}: React.TextareaHTMLAttributes<HTMLTextAreaElement>) {
	return (
		<textarea
			className={cn(
				"w-full border-2 border-black bg-white p-3 text-sm shadow-nbrtlsm-sm outline-none placeholder:text-neutral-400 focus:ring-2 focus:ring-black",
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
			className={cn(
				"h-10 w-full border-2 border-black bg-white px-3 text-sm shadow-nbrtlsm-sm outline-none focus:ring-2 focus:ring-black",
				className,
			)}
			{...props}
		/>
	)
}

/**
 * Label, control and help text as one unit. The label is tied to the control
 * by id rather than by wrapping, so screen readers announce the hint too.
 */
export function Field({
	label,
	hint,
	htmlFor,
	optional,
	children,
}: {
	label: string
	hint?: string
	htmlFor: string
	optional?: string
	children: React.ReactNode
}) {
	const hintId = hint ? `${htmlFor}-hint` : undefined

	return (
		<div className="space-y-1.5">
			<label
				htmlFor={htmlFor}
				className="block text-sm font-semibold"
			>
				{label}
				{optional ? (
					<span className="ml-1 font-normal text-neutral-500">
						({optional})
					</span>
				) : null}
			</label>
			{children}
			{hint ? (
				<p id={hintId} className="text-xs text-neutral-600">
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
			className="border-2 border-black bg-red-100 px-3 py-2 text-sm font-semibold"
		>
			{message}
		</p>
	)
}
