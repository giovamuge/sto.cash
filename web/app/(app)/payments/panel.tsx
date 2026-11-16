import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * The one white section a Pagamenti screen is made of: a 2px ink rule, a 20px
 * radius and the design's inner padding. Rows are divided by hairlines, never
 * boxed. `labelledBy` names the region by a visible heading; `srTitle` gives
 * it a heading nobody sees when the design has none.
 */
export function Panel({
	labelledBy,
	srTitle,
	className,
	children,
}: {
	labelledBy?: string
	srTitle?: string
	className?: string
	children: React.ReactNode
}) {
	const titleId = React.useId()
	return (
		<section
			aria-labelledby={srTitle ? titleId : labelledBy}
			className={cn(
				"section-shell px-4.5 pb-2 pt-1.5",
				className,
			)}
		>
			{srTitle ? (
				<h2 id={titleId} className="sr-only">
					{srTitle}
				</h2>
			) : null}
			{children}
		</section>
	)
}
