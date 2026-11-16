"use client"

import { useRef, useState } from "react"
import { useTranslations } from "next-intl"

import { AccountForm } from "@/app/(app)/payout-methods/account-form"
import { Input } from "@/components/ui/field"
import { MethodIcon } from "@/components/ui/method-icon"
import { detectPayoutMethod } from "@/lib/payouts/detect"
import {
	PAYOUT_METHOD_KINDS,
	type PayoutMethodKind,
} from "@/lib/payouts/method"

type Choice = { kind: PayoutMethodKind; value?: string }

/**
 * Adding a way to be paid, in as few moves as the input allows.
 *
 * Two doors into the same form. Pasting — an IBAN, a paypal.me or revolut.me
 * link, a Satispay link — picks the method and fills it in, so the whole flow
 * is paste, glance, save. The tiles are the door for someone who has nothing
 * on the clipboard yet. Either way, the form that opens asks only for what the
 * chosen method needs.
 */
export function QuickAdd({
	defaultHolder,
}: {
	defaultHolder?: string
}) {
	const t = useTranslations("payoutMethods")
	const [choice, setChoice] = useState<Choice | null>(null)
	const [text, setText] = useState("")
	const detected = detectPayoutMethod(text)
	const unrecognised = text.trim().length > 6 && !detected
	const paste = useRef<HTMLInputElement>(null)

	function open(next: Choice) {
		setChoice(next)
		setText("")
	}

	// The form that had focus is replaced by the paste field it came from.
	function close() {
		setChoice(null)
		requestAnimationFrame(() => paste.current?.focus())
	}

	/**
	 * A paste is a complete value, so it opens the form at once. Typing is
	 * not — "paypal.me/a" is a prefix, not a handle — so while typing the
	 * recognised method is offered and confirmed with Enter or a tap.
	 */
	function change(value: string, pasted: boolean) {
		const next = detectPayoutMethod(value)
		if (pasted && next) {
			open({ kind: next.kind, value: next.value })
			return
		}

		setText(value)
	}

	if (choice) {
		return (
			<div className="anim-reveal flex flex-col gap-4 p-4">
				<div className="flex items-center gap-3">
					<MethodIcon kind={choice.kind} />
					<span className="text-lead font-bold">
						{t(`kind.${choice.kind}`)}
					</span>
				</div>
				<AccountForm
					key={`${choice.kind}-${choice.value ?? ""}`}
					kind={choice.kind}
					initialValue={choice.value}
					defaultHolder={defaultHolder}
					onDone={close}
					onCancel={close}
				/>
			</div>
		)
	}

	return (
		<div className="flex flex-col gap-4 p-4">
			<div className="flex flex-col gap-1.5">
				<label htmlFor="quick-paste" className="micro-label">
					{t("quick.label")}
				</label>
				<Input
					ref={paste}
					id="quick-paste"
					value={text}
					onChange={(event) =>
						change(
							event.target.value,
							(event.nativeEvent as InputEvent)
								.inputType === "insertFromPaste",
						)
					}
					onKeyDown={(event) => {
						if (event.key === "Enter" && detected) {
							event.preventDefault()
							open({
								kind: detected.kind,
								value: detected.value,
							})
						}
					}}
					placeholder={t("quick.placeholder")}
					className="h-12 sm:text-lead"
					autoComplete="off"
					autoCapitalize="none"
					spellCheck={false}
				/>
				{detected ? (
					<button
						type="button"
						onClick={() =>
							open({
								kind: detected.kind,
								value: detected.value,
							})
						}
						className="press anim-pop flex w-fit items-center gap-2 rounded-full border-2 border-ink bg-honey py-1 pl-1 pr-3 text-meta font-bold"
					>
						<MethodIcon kind={detected.kind} size="sm" />
						{t("quick.continue", {
							method: t(`kind.${detected.kind}`),
						})}{" "}
						→
					</button>
				) : (
					<p
						className="text-meta text-ink-600"
						aria-live="polite"
					>
						{unrecognised
							? t("quick.unrecognised")
							: t("quick.hint")}
					</p>
				)}
			</div>

			<div className="grid grid-cols-2 gap-2.5 sm:grid-cols-4">
				{PAYOUT_METHOD_KINDS.map((kind) => (
					<button
						key={kind}
						type="button"
						onClick={() => open({ kind })}
						className="press flex items-center gap-3 rounded-button border-2 border-ink bg-paper-50 p-3 text-left shadow-hard-sm hover:bg-honey"
					>
						<MethodIcon kind={kind} size="sm" />
						<span className="text-meta font-bold">
							{t(`kind.${kind}`)}
						</span>
					</button>
				))}
			</div>
		</div>
	)
}
