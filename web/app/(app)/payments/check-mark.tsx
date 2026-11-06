/** The design's green check: a moss disc, an ink rim and an ink tick. */
export function CheckMark({ size = 26 }: { size?: number }) {
	return (
		<svg
			viewBox="0 0 48 48"
			width={size}
			height={size}
			aria-hidden="true"
			className="shrink-0"
		>
			<circle
				cx="24"
				cy="24"
				r="20.5"
				className="fill-moss stroke-ink"
				strokeWidth="3"
			/>
			<path
				d="M15 24.5 L21.5 31 L33 18"
				fill="none"
				className="stroke-ink"
				strokeWidth="4"
				strokeLinecap="round"
				strokeLinejoin="round"
			/>
		</svg>
	)
}
