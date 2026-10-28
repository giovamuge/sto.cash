import { cn } from "@/lib/cn"

/**
 * The name with the coin before it — the same coin as the app icon and the
 * favicon (docs/brand/coin.png). The size follows the surrounding text, so
 * each header keeps its own type scale and the coin keeps up with it.
 */
export function Wordmark({ className }: { className?: string }) {
	return (
		// A logotype: read as one name, and exempt from text contrast (WCAG
		// 1.4.3), so it is exposed as an image rather than as styled text.
		<span
			role="img"
			aria-label="sto.cash"
			className={cn(
				"inline-flex items-center gap-[0.3em]",
				className,
			)}
		>
			{/* eslint-disable-next-line @next/next/no-img-element -- a 128 px static file, already its own size */}
			<img
				src="/brand/coin.png"
				alt=""
				width={128}
				height={128}
				className="h-[1.1em] w-[1.1em]"
			/>
			<span>
				sto<span className="text-ember">.cash</span>
			</span>
		</span>
	)
}
