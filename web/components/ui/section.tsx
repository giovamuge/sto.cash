import * as React from "react"

import { cn } from "@/lib/cn"

/**
 * The console is built from exactly one container: a white panel with a 2px
 * ink rule. When it has a title, the title is a 16px bold `<h2>` in a row at
 * the top with an optional `aside` (a count, a hint, a close button) at the
 * other end. The `<h2>` names the region, so a screen reader can jump between
 * panels by heading.
 *
 * The tone picks how loudly the row speaks: `plain` and `action` read the same
 * (the call to action is a button, not a colour), `alert` is a panel waiting on
 * a person and gets a red title and a red accent on its left edge.
 */
type TitleTone = "plain" | "action" | "alert"

const TITLE_TONE: Record<TitleTone, string> = {
	plain: "",
	action: "",
	alert: "border-l-4 border-l-ember text-ember",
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
	/** The panel's title, a sentence-case label. */
	title?: React.ReactNode
	/** Right-hand side of the title row: a count, a hint, a close button. */
	aside?: React.ReactNode
	tone?: TitleTone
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
						"flex items-center justify-between gap-3 border-b-1.5 border-paper-300 px-4 py-3.5",
						TITLE_TONE[tone],
					)}
				>
					<h2
						id={titleId}
						className="text-title font-bold tracking-title"
					>
						{title}
					</h2>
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
				"anim-pop overflow-hidden rounded-section border-2 border-ink bg-ink text-paper-100",
				drop === "honey" ? "drop-honey" : "drop-ember",
				className,
			)}
		>
			<div className="flex items-center justify-between gap-3 border-b-1.5 border-paper-100/30 px-4 py-3.5">
				<h2
					className="text-title font-bold tracking-title"
					id={titleId}
				>
					{title}
				</h2>
				{aside}
			</div>
			{children}
		</section>
	)
}
