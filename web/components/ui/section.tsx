import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * The console is built from exactly one container, and it always names itself.
 *
 * The header strip is not decoration: it says which operation the panel
 * performs — `POST /payments`, `PAYMENTS LEDGER`, `NEEDS REVIEW` — in the
 * monospace face, so the surface reads as the API it drives. The tone picks how
 * loudly it says it: `action` for a panel that writes, `plain` for one that
 * reads, `alert` for one that is waiting on a person.
 *
 * The label is the section's `<h2>` and names the region, so a screen reader
 * can jump between panels by heading the way a sighted user scans the strips.
 */
type StripTone = "plain" | "action" | "alert"

const STRIP_TONE: Record<StripTone, string> = {
	plain: "bg-paper-50",
	action: "bg-honey",
	alert: "bg-ember-600 text-paper-50 border-b-paper-50",
}

export function Section({
	title,
	aside,
	tone = "plain",
	drop,
	className,
	bodyClassName,
	children,
	...props
}: {
	/** The strip's label. Rendered upper case by the caller, not by CSS. */
	title?: React.ReactNode
	/** Right-hand side of the strip: a count, a hint, a close button. */
	aside?: React.ReactNode
	tone?: StripTone
	/** Coloured offset shadow, for panels the console produced. */
	drop?: "honey" | "ember"
	bodyClassName?: string
} & React.HTMLAttributes<HTMLElement>) {
	const titleId = React.useId()
	return (
		<section
			aria-labelledby={title ? titleId : undefined}
			className={cn(
				"section-shell",
				drop === "honey" && "drop-honey",
				drop === "ember" && "drop-ember",
				className,
			)}
			{...props}
		>
			{title ? (
				<div
					className={cn(
						"section-strip flex items-center justify-between gap-3",
						STRIP_TONE[tone],
					)}
				>
					<h2 id={titleId}>{title}</h2>
					{aside}
				</div>
			) : null}
			<div className={bodyClassName}>{children}</div>
		</section>
	)
}

/**
 * A dark panel: generated output the console hands back — a share link, a mail
 * filter. Inverted so it never reads as another form to fill in.
 */
export function OutputSection({
	title,
	aside,
	drop = "honey",
	className,
	children,
}: {
	title: React.ReactNode
	aside?: React.ReactNode
	drop?: "honey" | "ember"
	className?: string
	children: React.ReactNode
}) {
	const titleId = React.useId()
	return (
		<section
			aria-labelledby={titleId}
			className={cn(
				"anim-pop overflow-hidden rounded-section border-3 border-ink bg-ink text-paper-100",
				drop === "honey" ? "drop-honey" : "drop-ember",
				className,
			)}
		>
			<div className="flex items-center justify-between gap-3 border-b-2 border-paper-100 px-4 py-2.5 font-mono text-2xs font-bold tracking-label">
				<h2 id={titleId}>{title}</h2>
				{aside}
			</div>
			{children}
		</section>
	)
}
