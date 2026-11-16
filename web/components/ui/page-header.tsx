import * as React from "react"
import Link from "next/link"

/**
 * Each view opens with a white header bar: a small line above (a "‹ back"
 * link when the page is a child of another, otherwise an optional eyebrow),
 * the one `<h1>`, and the page's primary action on the right. The subtitle is
 * capped at 62ch because it is a sentence to be read once.
 */
export function PageHeader({
	title,
	subtitle,
	aside,
	eyebrow,
	back,
}: {
	title: string
	subtitle?: string
	/** The page's primary action, or whatever sits on the right. */
	aside?: React.ReactNode
	/** A quiet line above the title. Ignored when `back` is given. */
	eyebrow?: string
	/** The parent this page belongs to; rendered as "‹ label". */
	back?: { href: string; label: string }
}) {
	return (
		<header className="flex flex-wrap items-center justify-between gap-x-6 gap-y-3 border-b-2 border-ink bg-paper-50 px-6 py-3.5">
			<div className="min-w-0">
				{back ? (
					<Link
						href={back.href}
						className="text-body font-semibold text-ink-600 no-underline hover:text-ink"
					>
						<span aria-hidden="true">‹ </span>
						{back.label}
					</Link>
				) : eyebrow ? (
					<p className="text-body font-semibold text-ink-600">
						{eyebrow}
					</p>
				) : null}
				<h1 className="text-display font-bold leading-tight tracking-display">
					{title}
				</h1>
				{subtitle ? (
					<p className="mt-1 max-w-[62ch] text-meta text-ink-600">
						{subtitle}
					</p>
				) : null}
			</div>
			{aside}
		</header>
	)
}

/** How wide a page's column is: a list, a page of settings, or one form. */
const BODY_WIDTH = {
	wide: "max-w-[1000px]",
	narrow: "max-w-[760px]",
	form: "max-w-[560px]",
} as const

/**
 * Everything below the header: one column centred in the space beside the
 * sidebar, 24px padding and 18px between sections. The width belongs to the
 * column, never to a section inside it, so a narrow page stays centred
 * instead of hugging the left edge. The generous bottom padding keeps the
 * last section clear of the floating tab bar on a phone.
 */
export function PageBody({
	children,
	width = "wide",
}: {
	children: React.ReactNode
	width?: keyof typeof BODY_WIDTH
}) {
	return (
		<div
			className={`anim-stagger mx-auto flex w-full flex-col gap-4.5 p-6 pb-16 ${BODY_WIDTH[width]}`}
		>
			{children}
		</div>
	)
}
