import type { ReactNode } from "react"

import { cn } from "@/lib/cn"

/**
 * Something worth having but not worth reading every time: closed until asked
 * for, opened with one tap or the keyboard, and announced as expanded or
 * collapsed by the browser itself. The native element, so there is nothing to
 * hydrate and it works before any script has loaded.
 */
export function Disclosure({
	title,
	open,
	className,
	children,
}: {
	/** Plain text, or a heading when the disclosure is a section of the page. */
	title: ReactNode
	/** Open on arrival: when there is already something inside to see. */
	open?: boolean
	className?: string
	children: ReactNode
}) {
	return (
		<details className={cn("group", className)} open={open}>
			<summary className="flex cursor-pointer items-center justify-between gap-3 py-3 text-body font-bold">
				{title}
				<span aria-hidden="true">
					<span className="group-open:hidden">▾</span>
					<span className="hidden group-open:inline">
						▴
					</span>
				</span>
			</summary>
			{children}
		</details>
	)
}
