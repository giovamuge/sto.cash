"use client"

import { useActionState, useRef } from "react"
import { useTranslations } from "next-intl"

import { unlockAction, type UnlockState } from "@/app/[slug]/actions"
import { SubmitButton } from "@/components/submit-button"

/**
 * The only thing a protected page shows before its code is typed: not the
 * owner's name, not how many ways they can be paid. One field, digits only,
 * filled from an SMS or the clipboard, and sent on its own at the sixth digit.
 */
export function PasscodeGate({ slug }: { slug: string }) {
	const t = useTranslations("profilePage")
	const [state, action] = useActionState<UnlockState, FormData>(
		unlockAction.bind(null, slug),
		{},
	)
	const form = useRef<HTMLFormElement>(null)

	return (
		<form
			ref={form}
			action={action}
			className="flex w-full flex-col items-center gap-3.5"
		>
			<label htmlFor="passcode" className="sr-only">
				{t("codeLabel")}
			</label>
			<input
				id="passcode"
				name="passcode"
				inputMode="numeric"
				autoComplete="one-time-code"
				pattern="[0-9]{6}"
				maxLength={6}
				autoFocus
				required
				aria-invalid={Boolean(state.error)}
				aria-describedby="passcode-error"
				onChange={(event) => {
					if (
						event.target.value.replace(/\D/g, "")
							.length === 6
					) {
						form.current?.requestSubmit()
					}
				}}
				className="h-14 w-40 rounded-tile border-2 border-paper-400 bg-paper-150 text-center font-mono text-callout font-bold tracking-code outline-none focus:border-ink focus:bg-paper-50"
			/>
			<p
				id="passcode-error"
				role="alert"
				className="min-h-4 text-meta font-bold text-ember"
			>
				{state.error ? t(`errors.${state.error}`) : null}
			</p>
			<SubmitButton size="lg" className="w-full">
				{t("open")}
			</SubmitButton>
		</form>
	)
}
