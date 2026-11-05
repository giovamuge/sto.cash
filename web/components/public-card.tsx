import * as React from "react"

import { Wordmark } from "@/components/ui/wordmark"

/**
 * The frame both public pages share — a payment link and a profile link.
 *
 * A white header with the wordmark, one centred column on the page
 * background (the sections inside carry their own borders), and the footer
 * strip with the notice.
 */
export function PublicCard({
	aside,
	footer,
	children,
}: {
	aside?: React.ReactNode
	footer: React.ReactNode
	children: React.ReactNode
}) {
	return (
		<div className="flex min-h-dvh flex-col">
			<header className="flex items-center justify-between gap-3 border-b-2 border-ink bg-paper-50 px-5 py-3">
				<span className="text-title font-bold tracking-display">
					<Wordmark />
				</span>
				{aside}
			</header>

			<main className="flex flex-1 justify-center px-4 pb-10 pt-7">
				<div className="anim-enter flex w-full max-w-[460px] flex-col gap-4">
					{children}
				</div>
			</main>

			<footer className="border-t-2 border-ink bg-paper-250 px-5 py-3.5 text-xs text-ink-700">
				<p className="max-w-[60ch] text-pretty">{footer}</p>
			</footer>
		</div>
	)
}
