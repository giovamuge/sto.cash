import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * One option of a choice shown as a card: a radio among its siblings, or a
 * checkbox on its own. The whole card is the label, so it is one large target;
 * a chosen card fills with honey, and keyboard focus rings the card even when
 * the input itself is hidden (`hideInput`) — a card whose only focus cue is
 * the browser's tiny native ring, or none, cannot be used from the keyboard.
 *
 * The layout inside is the caller's: pass `items-start`, `flex-col` and the
 * like in `className`.
 */
export function ChoiceCard({
	type = "radio",
	hideInput = false,
	className,
	inputClassName,
	children,
	...input
}: Omit<React.ComponentProps<"input">, "type" | "className"> & {
	type?: "radio" | "checkbox"
	/** For cards whose content says what they are without a radio dot. */
	hideInput?: boolean
	className?: string
	inputClassName?: string
}) {
	return (
		<label
			className={cn(
				"flex cursor-pointer items-center gap-3 rounded-tile border-2 border-ink bg-paper-50 p-3 has-[:checked]:bg-honey has-[:checked]:shadow-ring hover:bg-paper-100 has-[:checked]:hover:bg-honey has-[:focus-visible]:ring-3 has-[:focus-visible]:ring-focus has-[:focus-visible]:ring-offset-2 has-[:focus-visible]:ring-offset-paper-100",
				className,
			)}
		>
			<input
				type={type}
				className={cn(
					hideInput
						? "sr-only"
						: type === "checkbox"
							? "h-4 w-4 accent-ink"
							: undefined,
					inputClassName,
				)}
				{...input}
			/>
			{children}
		</label>
	)
}
