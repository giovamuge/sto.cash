"use client"

import { useActionState, useRef } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import { unlockAction, type UnlockState } from "@/app/[slug]/actions"
import { Button } from "@/components/ui/button"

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
			className="flex flex-col items-center gap-4"
		>
			<label
				htmlFor="passcode"
				className="text-center text-sm font-bold"
			>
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
				className="h-16 w-full max-w-[260px] rounded-[14px] border-3 border-ink bg-paper-100 text-center font-mono text-[32px] font-extrabold tracking-[0.4em] outline-none focus:ring-2 focus:ring-ink"
			/>
			<p
				id="passcode-error"
				role="alert"
				className="min-h-4 text-xs font-bold text-ember-600"
			>
				{state.error ? t(`errors.${state.error}`) : null}
			</p>
			<Submit label={t("open")} />
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button
			type="submit"
			disabled={pending}
			className={pending ? "anim-busy" : undefined}
		>
			{label} →
		</Button>
	)
}
