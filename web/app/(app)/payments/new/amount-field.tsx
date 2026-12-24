import type { RefObject } from "react"
import { useTranslations } from "next-intl"

import { Field, fieldErrorId } from "@/components/ui/field"

const SYMBOL: Record<string, string> = {
	EUR: "€",
	USD: "$",
	GBP: "£",
}

/** The amount, large: the one thing a request cannot do without. */
export function AmountField({
	amount,
	onAmountChange,
	currency,
	error,
	inputRef,
}: {
	amount: string
	onAmountChange: (value: string) => void
	currency: string
	error?: string
	inputRef: RefObject<HTMLInputElement | null>
}) {
	const t = useTranslations("request")

	return (
		<Field
			label={t("amount")}
			htmlFor="amount"
			error={error}
			className="gap-0 [&>label]:sr-only"
		>
			<div className="flex items-center gap-1.5 border-b-2 border-ink pb-1.5 focus-within:border-focus">
				<span
					aria-hidden="true"
					className="text-display-lg font-bold"
				>
					{SYMBOL[currency] ?? currency}
				</span>
				<input
					ref={inputRef}
					id="amount"
					name="amount"
					value={amount}
					onChange={(event) =>
						onAmountChange(event.target.value)
					}
					aria-invalid={error ? true : undefined}
					aria-describedby={
						error ? fieldErrorId("amount") : undefined
					}
					// Not type="number": it refuses the comma an Italian
					// keyboard produces. The action parses both.
					type="text"
					inputMode="decimal"
					placeholder={t("amountPlaceholder")}
					autoComplete="off"
					autoFocus
					className="min-w-0 flex-1 border-0 bg-transparent p-0 text-display-2xl font-bold tracking-display outline-none placeholder:text-paper-600"
				/>
			</div>
		</Field>
	)
}
