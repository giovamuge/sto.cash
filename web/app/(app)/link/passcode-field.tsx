"use client"

import { useState } from "react"
import { useTranslations } from "next-intl"

import { FormRow } from "@/components/ui/form-rows"
import { pillClasses, segmentedClasses } from "@/components/ui/pill"

type Mode = "keep" | "set" | "remove"

/**
 * Whether the page asks for a code. Off by default: a link that opens is what
 * people expect, and the code is for the owner who shares it more widely than
 * they would like everyone to read.
 */
export function PasscodeField({
	hasPasscode,
}: {
	hasPasscode: boolean
}) {
	const t = useTranslations("link")
	const [mode, setMode] = useState<Mode>("keep")
	const protectedNow =
		mode === "set" || (mode === "keep" && hasPasscode)

	const options: readonly { value: Mode; label: string }[] =
		hasPasscode
			? [
					{ value: "keep", label: t("passcode.keep") },
					{ value: "set", label: t("passcode.change") },
					{ value: "remove", label: t("passcode.remove") },
				]
			: [
					{ value: "keep", label: t("passcode.open") },
					{ value: "set", label: t("passcode.protect") },
				]

	return (
		<>
			<FormRow
				label={t("passcode.title")}
				hintId="passcode-hint"
				hint={
					protectedNow
						? t("passcode.protectedHint")
						: t("passcode.openHint")
				}
			>
				<input
					type="hidden"
					name="passcodeMode"
					value={mode}
				/>
				<div
					role="group"
					aria-label={t("passcode.title")}
					aria-describedby="passcode-hint"
					className={segmentedClasses("gap-0.5 p-0.5")}
				>
					{options.map((option) => (
						<button
							key={option.value}
							type="button"
							aria-pressed={mode === option.value}
							onClick={() => setMode(option.value)}
							className={pillClasses({
								selected: mode === option.value,
								className: "rounded-row px-3 py-0.5",
							})}
						>
							{option.label}
						</button>
					))}
				</div>
			</FormRow>

			{mode === "set" ? (
				<FormRow
					label={t("passcode.label")}
					htmlFor="passcode"
				>
					<input
						id="passcode"
						name="passcode"
						inputMode="numeric"
						autoComplete="off"
						pattern="[0-9]{6}"
						maxLength={6}
						placeholder="••••••"
						autoFocus
						required
						className="anim-pop h-11 w-48 rounded-row border-2 border-transparent bg-paper-150 text-center font-mono text-callout font-extrabold tracking-code outline-none focus:border-ink focus:bg-paper-50"
					/>
				</FormRow>
			) : null}
		</>
	)
}
