import * as React from "react"

/**
 * Each view opens by saying what it is and what the rule behind it is. The
 * subtitle is capped at 62ch because it is a sentence to be read once, not a
 * column of body text.
 */
export function PageHeader({
	title,
	subtitle,
	aside,
}: {
	title: string
	subtitle?: string
	aside?: React.ReactNode
}) {
	return (
		<header className="flex flex-wrap items-end justify-between gap-6 border-b-3 border-ink px-6 pb-5 pt-6 md:px-8">
			<div>
				<h1 className="text-[30px] font-bold leading-tight tracking-[-0.01em]">
					{title}
				</h1>
				{subtitle ? (
					<p className="mt-1.5 max-w-[62ch] text-xs text-ink-700">
						{subtitle}
					</p>
				) : null}
			</div>
			{aside}
		</header>
	)
}

/**
 * Everything below the header. Sections are separated by one rhythm, and the
 * generous bottom padding keeps the last one clear of the viewport edge while
 * scrolling.
 */
export function PageBody({
	children,
}: {
	children: React.ReactNode
}) {
	return (
		<div className="anim-stagger flex flex-col gap-[26px] px-6 pb-16 pt-6 md:px-8">
			{children}
		</div>
	)
}

/**
 * The mailbox heartbeat, shown beside the page title.
 *
 * It reports the checkpoint the IMAP receiver actually advanced, so it is a
 * fact rather than a decoration: when it stops moving, ingestion has stopped,
 * and that is precisely when someone needs to know.
 */
export function PollIndicator({
	label,
	live,
}: {
	label: string
	live: boolean
}) {
	return (
		<div className="whitespace-nowrap rounded-full border-2 border-ink bg-paper-200 px-3.5 py-2 font-mono text-[10px] tracking-[0.08em]">
			<span
				className={
					live ? "anim-blink text-moss" : "text-ink-600"
				}
			>
				●
			</span>{" "}
			{label}
		</div>
	)
}
