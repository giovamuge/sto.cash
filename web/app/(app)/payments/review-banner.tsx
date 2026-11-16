import Link from "next/link"
import { getTranslations } from "next-intl/server"

/**
 * The way into "Da verificare": a white banner with a hard black shadow, shown
 * only while something waits on the owner. It is a link to the screen where
 * the decision is made, not a place to decide.
 */
export async function ReviewBanner({ count }: { count: number }) {
	const t = await getTranslations("payments")

	return (
		<Link
			href="/payments/review"
			className="press flex w-full items-center gap-3 rounded-card border-2 border-ink bg-paper-50 px-3.5 py-2.5 text-left no-underline shadow-hard [--press:4px] active:shadow-none"
		>
			<svg
				viewBox="0 0 48 48"
				width="30"
				height="30"
				aria-hidden="true"
				className="shrink-0"
			>
				<circle
					cx="24"
					cy="24"
					r="20.5"
					className="fill-ember-dot stroke-ink"
					strokeWidth="3"
				/>
				<path
					d="M24 13 V27"
					className="stroke-paper-50"
					strokeWidth="4.5"
					strokeLinecap="round"
				/>
				<circle
					cx="24"
					cy="34"
					r="2.8"
					className="fill-paper-50"
				/>
			</svg>
			<span className="min-w-0 flex-1">
				<span className="block text-lead font-bold">
					{t("reviewBanner", { count })}
				</span>
				<span className="block text-meta text-ink-600">
					{t("reviewHint")}
				</span>
			</span>
			<span className="font-bold">{t("reviewGo")} ›</span>
		</Link>
	)
}
