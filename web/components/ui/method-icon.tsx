import { cn } from "@/lib/cn"
import type { PayoutMethodKind } from "@/lib/payouts/method"

/**
 * A payout method's mark: a lettermark on the service's own colour, or a bank
 * glyph. Recognisable at a glance in a list of four, without shipping anyone's
 * logo — which would need licensing and a request per image.
 */
const STYLE: Record<
	PayoutMethodKind,
	{ bg: string; letter?: string }
> = {
	iban: { bg: "bg-ink text-paper-50" },
	paypal: { bg: "bg-brand-paypal text-paper-50", letter: "P" },
	revolut: { bg: "bg-brand-revolut text-paper-50", letter: "R" },
	satispay: { bg: "bg-brand-satispay text-paper-50", letter: "S" },
}

export function MethodIcon({
	kind,
	size = "md",
	className,
}: {
	kind: PayoutMethodKind
	size?: "sm" | "md" | "lg"
	className?: string
}) {
	const style = STYLE[kind]

	return (
		<span
			aria-hidden="true"
			className={cn(
				"inline-flex shrink-0 items-center justify-center rounded-full border-2 border-ink font-bold",
				size === "sm" && "h-7 w-7 text-xs",
				size === "md" && "h-10 w-10 text-lead",
				size === "lg" && "h-12 w-12 text-callout",
				style.bg,
				className,
			)}
		>
			{style.letter ?? <BankGlyph />}
		</span>
	)
}

function BankGlyph() {
	return (
		<svg
			viewBox="0 0 24 24"
			className="h-[55%] w-[55%]"
			fill="none"
			stroke="currentColor"
			strokeWidth="2.2"
			strokeLinecap="round"
			strokeLinejoin="round"
		>
			<path d="M3 10 12 4l9 6" />
			<path d="M5 10v8M9.5 10v8M14.5 10v8M19 10v8" />
			<path d="M3 20h18" />
		</svg>
	)
}
