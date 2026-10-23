"use client"

import { useState } from "react"
import { useTranslations } from "next-intl"

import { cn } from "@/lib/cn"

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
		<fieldset className="flex flex-col gap-3">
			<legend className="micro-label mb-1.5">
				{t("passcode.title")}
			</legend>
			<input type="hidden" name="passcodeMode" value={mode} />
			<div className="flex flex-wrap gap-2">
				{options.map((option) => (
					<button
						key={option.value}
						type="button"
						aria-pressed={mode === option.value}
						onClick={() => setMode(option.value)}
						className={cn(
							"press rounded-full border-2 border-ink px-3 py-1.5 text-xs font-bold",
							mode === option.value
								? "bg-ink text-paper-100"
								: "bg-paper-50",
						)}
					>
						{option.label}
					</button>
				))}
			</div>

			{mode === "set" ? (
				<input
					name="passcode"
					inputMode="numeric"
					autoComplete="off"
					pattern="[0-9]{6}"
					maxLength={6}
					placeholder="••••••"
					aria-label={t("passcode.label")}
					autoFocus
					required
					className="anim-pop h-14 w-full max-w-[240px] rounded-[14px] border-3 border-ink bg-paper-100 text-center font-mono text-[26px] font-extrabold tracking-[0.4em] outline-none focus:ring-2 focus:ring-ink"
				/>
			) : null}

			<p className="text-[11px] text-ink-700">
				{protectedNow
					? t("passcode.protectedHint")
					: t("passcode.openHint")}
			</p>
		</fieldset>
	)
}
