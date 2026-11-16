import { getTranslations } from "next-intl/server"

import { DetailRow } from "@/components/payee/detail-row"
import { CopyButton } from "@/components/copy-button"
import { cn } from "@/lib/cn"

const EMPHASIS = {
	bold: "font-bold",
	strong: "font-bold text-lead",
	token: "font-bold",
} as const

/**
 * A fact about how to pay, with the button to copy it — the payer pastes
 * these into their banking app, and retyping an IBAN is how mistakes happen.
 *
 * Each button is named for what it copies ("Copy IBAN") so several in a
 * column do not all read "Copy", and is a full-size touch target: this is the
 * public page, used on a phone with one thumb.
 */
export async function CopyRow({
	label,
	value,
	display = value,
	copyValue = value,
	mono = true,
	stacked = false,
	emphasis = "bold",
}: {
	label: string
	/** What is shown, and by default what is copied. */
	value: string
	/** Shown instead of `value`, e.g. an IBAN in groups of four. */
	display?: string
	/** Copied instead of `value`, e.g. an IBAN without its spaces. */
	copyValue?: string
	mono?: boolean
	stacked?: boolean
	/** `token` is the reference the payer must put in the note. */
	emphasis?: "bold" | "strong" | "token"
}) {
	const t = await getTranslations("pay")
	const common = await getTranslations("common")

	return (
		<DetailRow
			label={label}
			mono={mono}
			stacked={stacked}
			value={
				<span className={cn(EMPHASIS[emphasis])}>
					{display}
				</span>
			}
			action={
				<CopyButton
					value={copyValue}
					label={common("copy")}
					copiedLabel={common("copied")}
					accessibleLabel={t("copyField", { field: label })}
					variant="ghost"
					size="xs"
					className="touch-target min-h-11 min-w-11"
				/>
			}
		/>
	)
}
