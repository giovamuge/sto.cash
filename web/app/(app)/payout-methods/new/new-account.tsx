"use client"

import { useState } from "react"
import { useRouter } from "next/navigation"
import { useTranslations } from "next-intl"

import { AccountForm } from "@/app/(app)/payout-methods/account-form"
import { pillClasses, segmentedClasses } from "@/components/ui/pill"
import { detectPayoutMethod } from "@/lib/payouts/detect"
import type { PayoutMethodKind } from "@/lib/payouts/method"

/** The design's order of the type control. */
const TYPES: readonly PayoutMethodKind[] = [
	"iban",
	"paypal",
	"satispay",
	"revolut",
]

type Choice = { kind: PayoutMethodKind; value?: string }

/**
 * The design's "Nuovo conto": one white section, the type as a segmented
 * control, then the fields of that type. Pasting an IBAN or a PayPal,
 * Revolut or Satispay link into the identifier field switches to the type it
 * belongs to and fills it in, so the whole flow stays paste, glance, save.
 */
export function NewAccount({
	defaultHolder,
}: {
	defaultHolder?: string
}) {
	const t = useTranslations("payoutMethods")
	const router = useRouter()
	const [choice, setChoice] = useState<Choice>({ kind: "iban" })

	function paste(event: React.ClipboardEvent<HTMLElement>) {
		const target = event.target as HTMLInputElement
		if (target.name !== "iban" && !target.name?.endsWith("Handle")) {
			return
		}

		const found = detectPayoutMethod(
			event.clipboardData.getData("text"),
		)
		if (found && found.kind !== choice.kind) {
			event.preventDefault()
			setChoice({ kind: found.kind, value: found.value })
		}
	}

	return (
		<section
			aria-label={t("new.title")}
			onPasteCapture={paste}
			className="section-shell flex w-full max-w-[560px] flex-col gap-3.5 p-5.5"
		>
			<div role="group" aria-labelledby="account-type">
				<div
					id="account-type"
					className="micro-label mb-1.5 text-ink-700"
				>
					{t("new.type")}
				</div>
				<div className={segmentedClasses("gap-0.5 p-0.5")}>
					{TYPES.map((kind) => (
						<button
							key={kind}
							type="button"
							aria-pressed={kind === choice.kind}
							onClick={() => setChoice({ kind })}
							className={pillClasses({
								selected: kind === choice.kind,
								className: "py-1",
							})}
						>
							{t(`kind.${kind}`)}
						</button>
					))}
				</div>
			</div>

			<AccountForm
				key={`${choice.kind}-${choice.value ?? ""}`}
				kind={choice.kind}
				initialValue={choice.value}
				defaultHolder={defaultHolder}
				onDone={() => router.push("/payout-methods")}
			/>
		</section>
	)
}
