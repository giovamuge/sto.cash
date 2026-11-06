import * as React from "react"
import { useTranslations } from "next-intl"

import { Bone } from "@/components/ui/skeleton"

/**
 * A titled part of the payment's one section, set off by a hairline. Not a
 * panel of its own: the page has a single white section, and its parts are
 * separated by rules.
 */
export function DetailBlock({
	title,
	aside,
	children,
}: {
	title: string
	aside?: React.ReactNode
	children: React.ReactNode
}) {
	const titleId = React.useId()
	return (
		<section
			aria-labelledby={titleId}
			className="mt-4 border-t-1.5 border-paper-300 pt-3"
		>
			<div className="mb-2 flex items-center justify-between gap-3">
				<h2 id={titleId} className="text-title font-bold">
					{title}
				</h2>
				{aside}
			</div>
			{children}
		</section>
	)
}

/** A part still on its way, drawn inside the section it will land in. */
export function BlockSkeleton() {
	const t = useTranslations("common")
	return (
		<div
			role="status"
			aria-busy="true"
			className="mt-4 space-y-2.5 border-t-1.5 border-paper-300 pt-3"
		>
			<span className="sr-only">{t("loading")}</span>
			<Bone className="h-3 w-32" />
			<Bone className="h-4 w-2/3" />
		</div>
	)
}
