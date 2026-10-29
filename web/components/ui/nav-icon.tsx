/**
 * The navigation's glyphs, drawn inline: a handful of icons do not justify an icon
 * library in the bundle, and inline SVG inherits `currentColor`, so the active
 * state needs no second asset.
 */
export type NavIconName =
	| "requests"
	| "accounts"
	| "link"
	| "email"
	| "banks"
	| "review"
	| "settings"

const PATHS: Record<NavIconName, React.ReactNode> = {
	requests: (
		<>
			<path d="M6 3h9l4 4v14H6z" />
			<path d="M14 3v5h5M9 13h7M9 17h5" />
		</>
	),
	accounts: (
		<>
			<path d="M3 10 12 4l9 6" />
			<path d="M5 10v8M9.5 10v8M14.5 10v8M19 10v8M3 20h18" />
		</>
	),
	email: (
		<>
			<rect x="3" y="5" width="18" height="14" rx="2" />
			<path d="m3 7 9 6 9-6" />
		</>
	),
	banks: (
		<>
			<path d="M6 16V11a6 6 0 0 1 12 0v5l2 2H4z" />
			<path d="M10 21h4" />
		</>
	),
	review: (
		<>
			<circle cx="12" cy="12" r="9" />
			<path d="M12 7v6M12 16.5v.5" />
		</>
	),
	link: (
		<>
			<path d="M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1" />
			<path d="M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1" />
		</>
	),
	settings: (
		<>
			<circle cx="12" cy="12" r="3" />
			<path d="M12 2v3M12 19v3M4.2 4.2l2.1 2.1M17.7 17.7l2.1 2.1M2 12h3M19 12h3M4.2 19.8l2.1-2.1M17.7 6.3l2.1-2.1" />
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
			viewBox="0 0 24 24"
			aria-hidden="true"
			className={className ?? "h-5 w-5"}
			fill="none"
			stroke="currentColor"
			strokeWidth="2"
			strokeLinecap="round"
			strokeLinejoin="round"
		>
			{PATHS[name]}
		</svg>
	)
}
