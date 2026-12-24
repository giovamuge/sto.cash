import { cn } from "@/lib/cn"

/**
 * The coin: the same image as the favicon and the app icon, from one source
 * (docs/brand/coin.png). Sized by the caller (`h-8 w-8`); decorative.
 */
export function LogoMark({ className }: { className?: string }) {
	return (
		// eslint-disable-next-line @next/next/no-img-element -- a 128 px static file, already its own size
		<img
			src="/brand/coin.png"
			alt=""
			width={128}
			height={128}
			className={cn("shrink-0", className)}
		/>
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
