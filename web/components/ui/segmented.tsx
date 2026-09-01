"use client"

import { cn } from "@/lib/cn"

/**
 * A row of mutually exclusive choices, welded into one pill.
 *
 * A `<select>` would submit the same value, but the choices here change what
 * the rest of the form asks for — pick PayPal and the IBAN fields are not
 * merely optional, they are gone — so the options have to stay visible while
 * being chosen. Ink fill marks the selection; there is no other affordance to
 * read, which is why the fill is total rather than a tint.
 *
 * When `name` is set the value also submits with the form, so the server action
 * sees the choice without the parent lifting it into a hidden input of its own.
 */
export function SegmentedControl<T extends string>({
	value,
	onChange,
	options,
	name,
	className,
}: {
	value: T
	onChange: (value: T) => void
	options: readonly { value: T; label: string }[]
	name?: string
	className?: string
}) {
	return (
		<div
			className={cn(
				"flex w-fit max-w-full overflow-hidden rounded-full border-2 border-ink",
				className,
			)}
			role="group"
		>
			{options.map((option, index) => {
				const selected = option.value === value
				return (
					<button
						key={option.value}
						type="button"
						aria-pressed={selected}
						onClick={() => onChange(option.value)}
						className={cn(
							"press px-3.5 py-2 text-[11px] font-bold",
							index < options.length - 1 &&
								"border-r-2 border-ink",
							selected
								? "bg-ink text-paper-100"
								: "bg-transparent text-ink hover:bg-honey",
						)}
					>
						{option.label}
					</button>
				)
			})}
			{name ? (
				<input type="hidden" name={name} value={value} />
			) : null}
		</div>
	)
}
