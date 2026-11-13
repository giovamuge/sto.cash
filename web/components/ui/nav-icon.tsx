import { cn } from "@/lib/cn"

/**
 * The navigation's glyphs, drawn inline: a handful of icons do not justify an
 * icon library in the bundle. Each is a small coloured illustration with a
 * 3-unit ink stroke on a 48-unit grid, filled from the palette's classes.
 */
export type NavIconName =
	"home" | "requests" | "accounts" | "inbox" | "settings"

const FILL = "stroke-ink"

const PATHS: Record<NavIconName, React.ReactNode> = {
	// Home: the house.
	home: (
		<>
			<path
				d="M8 22 V40 A2 2 0 0 0 10 42 H38 A2 2 0 0 0 40 40 V22"
				className="fill-moss"
				strokeLinejoin="round"
			/>
			<path
				d="M4 24 L24 6 L44 24 Z"
				className="fill-honey"
				strokeLinejoin="round"
			/>
			<rect
				x="19"
				y="29"
				width="10"
				height="13"
				rx="2.5"
				className="fill-paper-50"
			/>
		</>
	),
	// Requests: the coin.
	requests: (
		<>
			<circle cx="24" cy="24" r="20.5" className="fill-honey" />
			<circle
				cx="24"
				cy="24"
				r="13.5"
				className="fill-tangerine"
			/>
			<path
				d="M29.5 18.6 A7 7 0 1 0 29.5 29.4 M17 22 H26 M17 26 H26"
				fill="none"
				strokeLinecap="round"
			/>
		</>
	),
	// Accounts: the wallet.
	accounts: (
		<>
			<path
				d="M10 13 L31 6.5 L34 13"
				className="fill-honey"
				strokeLinejoin="round"
			/>
			<rect
				x="5"
				y="13"
				width="38"
				height="28"
				rx="6"
				className="fill-moss"
			/>
			<rect
				x="28"
				y="22"
				width="15"
				height="10"
				rx="4"
				className="fill-honey"
			/>
			<circle cx="34" cy="27" r="2" className="fill-ink" />
		</>
	),
	// Inbox: the envelope with its badge.
	inbox: (
		<>
			<rect
				x="5"
				y="10"
				width="38"
				height="28"
				rx="6"
				className="fill-violet"
			/>
			<path
				d="M8 14 L24 26 L40 14"
				fill="none"
				strokeLinejoin="round"
				strokeLinecap="round"
			/>
			<circle
				cx="38"
				cy="11"
				r="6"
				className="fill-tangerine"
			/>
		</>
	),
	// Settings: the cog.
	settings: (
		<>
			<g className="fill-tangerine">
				<rect x="19.5" y="3" width="9" height="42" rx="3" />
				<rect
					x="19.5"
					y="3"
					width="9"
					height="42"
					rx="3"
					transform="rotate(60 24 24)"
				/>
				<rect
					x="19.5"
					y="3"
					width="9"
					height="42"
					rx="3"
					transform="rotate(120 24 24)"
				/>
			</g>
			<circle cx="24" cy="24" r="13" className="fill-honey" />
			<circle cx="24" cy="24" r="5" className="fill-paper-50" />
		</>
	),
}

export function NavIcon({
	name,
	className,
}: {
	name: NavIconName
	className?: string
}) {
	return (
		<svg
			viewBox="0 0 48 48"
			aria-hidden="true"
			className={cn(FILL, className ?? "h-7 w-7")}
			strokeWidth="3"
		>
			{PATHS[name]}
		</svg>
	)
}
