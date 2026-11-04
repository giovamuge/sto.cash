import { useFormatter } from "next-intl"

import { STYLES, type MomentStyle } from "@/lib/format"

/**
 * A moment as a `<time>`: readable in the visitor's language, and carrying
 * the exact value for anything that wants it. For text that goes inside a
 * message use `formatMoment`, which gives a string.
 */
export function DateTime({
	value,
	style = "moment",
	className,
}: {
	/** An ISO timestamp. */
	value: string
	style?: MomentStyle
	className?: string
}) {
	const format = useFormatter()

	return (
		<time dateTime={value} className={className}>
			{format.dateTime(new Date(value), STYLES[style])}
		</time>
	)
}
