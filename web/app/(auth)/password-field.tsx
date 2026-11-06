"use client"

import { useId, useState } from "react"
import { useTranslations } from "next-intl"

import { Input } from "@/components/ui/field"

/**
 * The password field, with the "Mostra" toggle at the right of its label as the
 * design has it. The toggle is a button that says what it does and whether it
 * is on; the field keeps its autocomplete hint so a password manager still
 * knows whether this is a new or a current password.
 */
export function PasswordField({
	label,
	autoComplete,
	placeholder,
	minLength,
}: {
	label: string
	autoComplete: "current-password" | "new-password"
	placeholder?: string
	minLength?: number
}) {
	const t = useTranslations("auth.password")
	const [shown, setShown] = useState(false)
	const id = useId()

	return (
		<div className="flex flex-col gap-1.5">
			<div className="flex items-baseline justify-between gap-3">
				<label htmlFor={id} className="micro-label">
					{label}
				</label>
				<button
					type="button"
					aria-pressed={shown}
					aria-controls={id}
					onClick={() => setShown((current) => !current)}
					className="cursor-pointer border-0 bg-transparent p-0 text-meta font-semibold text-ink-600 hover:text-ink"
				>
					{shown ? t("hide") : t("show")}
				</button>
			</div>
			<Input
				id={id}
				name="password"
				type={shown ? "text" : "password"}
				autoComplete={autoComplete}
				placeholder={placeholder}
				minLength={minLength}
				required
			/>
		</div>
	)
}
