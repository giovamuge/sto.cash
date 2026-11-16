import { cn } from "@/lib/cn"

const SIZES = {
	xs: "h-7.5 w-7.5 border-2 border-ink text-meta",
	sm: "h-8.5 w-8.5 border-2 border-ink text-xs",
	md: "h-9 w-9 border-2 border-ink text-sm",
	lg: "h-16 w-16 border-2 border-ink text-display-xs",
	xl: "h-20 w-20 border-2 border-ink text-display",
} as const

/**
 * A person, by their picture or — until they have one — the first letter of
 * their name on the accent. The initial is decoration (the name is always
 * beside it), so the circle is hidden from assistive technology.
 */
export function Avatar({
	name,
	src,
	size = "md",
	className,
}: {
	name: string | null | undefined
	/** The picture, when there is one. */
	src?: string
	size?: keyof typeof SIZES
	className?: string
}) {
	const classes = cn(
		"flex shrink-0 items-center justify-center rounded-full",
		SIZES[size],
		className,
	)

	if (src) {
		return (
			// eslint-disable-next-line @next/next/no-img-element -- already scaled when uploaded
			<img
				src={src}
				alt=""
				className={cn(classes, "object-cover")}
			/>
		)
	}

	return (
		<span
			aria-hidden="true"
			className={cn(
				classes,
				"border-2 border-ink bg-violet font-bold text-ink",
			)}
		>
			{(name?.trim().charAt(0) || "?").toUpperCase()}
		</span>
	)
}
