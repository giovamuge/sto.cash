import { cn } from "@/lib/cn"

/**
 * The coin: honey outside, tangerine inside, a stroked "c" in the middle. The
 * same mark the app icon uses, drawn inline so it takes its colours from the
 * palette. Sized by the caller (`h-8 w-8`); decorative.
 */
export function LogoMark({ className }: { className?: string }) {
	return (
		<svg
			viewBox="0 0 48 48"
			aria-hidden="true"
			className={cn("shrink-0", className)}
		>
			<circle
				cx="24"
				cy="24"
				r="20.5"
				strokeWidth="3"
				className="fill-honey stroke-ink"
			/>
			<circle
				cx="24"
				cy="24"
				r="13.5"
				strokeWidth="3"
				className="fill-tangerine stroke-ink"
			/>
			<path
				d="M29.5 18.6 A7 7 0 1 0 29.5 29.4 M17 22 H26 M17 26 H26"
				fill="none"
				strokeWidth="3"
				strokeLinecap="round"
				className="stroke-ink"
			/>
		</svg>
	)
}

/**
 * The mark with the name after it. The size follows the surrounding text, so
 * each header keeps its own type scale and the coin keeps up with it. With
 * `markOnly` the name is dropped (a collapsed sidebar) but stays the accessible
 * label.
 */
export function Wordmark({
	className,
	markOnly = false,
}: {
	className?: string
	markOnly?: boolean
}) {
	return (
		// A logotype: read as one name, and exempt from text contrast (WCAG
		// 1.4.3), so it is exposed as an image rather than as styled text.
		<span
			role="img"
			aria-label="sto.cash"
			className={cn(
				"inline-flex items-center gap-[0.4em] font-bold tracking-display",
				className,
			)}
		>
			<LogoMark className="h-[1.6em] w-[1.6em]" />
			{markOnly ? null : <span>sto.cash</span>}
		</span>
	)
}
