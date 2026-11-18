import { cn } from "@/lib/cn"

/**
 * Where the user is in a guided flow, and how much is left. Steps behind are
 * ticked, the current one is filled, and the ones ahead are only outlined — so
 * the length of the flow is known before starting it.
 */
export function Stepper({
	steps,
	current,
	className,
}: {
	steps: readonly string[]
	current: number
	/** A negative margin, when it must reach the edges of a padded panel. */
	className?: string
}) {
	return (
		<ol
			className={cn(
				"flex items-center gap-2 border-b-1.5 border-paper-300 bg-paper-100 px-4 py-3",
				className,
			)}
		>
			{steps.map((label, index) => {
				const done = index < current
				const active = index === current

				return (
					<li
						key={label}
						aria-current={active ? "step" : undefined}
						className="flex min-w-0 flex-1 items-center gap-2 last:flex-none"
					>
						<span
							className={cn(
								"flex h-7 w-7 shrink-0 items-center justify-center rounded-full border-2 border-ink text-xs font-bold",
								done && "bg-moss text-ink",
								active && "bg-honey",
								!done &&
									!active &&
									"bg-paper-50 text-ink-600",
							)}
						>
							{done ? "✓" : index + 1}
						</span>
						<span
							className={cn(
								"truncate text-xs font-bold",
								active
									? "text-ink"
									: "hidden text-ink-600 sm:inline",
							)}
						>
							{label}
						</span>
						{index < steps.length - 1 ? (
							<span
								aria-hidden="true"
								className={cn(
									"h-0.5 flex-1",
									done ? "bg-moss" : "bg-paper-400",
								)}
							/>
						) : null}
					</li>
				)
			})}
		</ol>
	)
}
