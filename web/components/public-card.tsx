import * as React from "react"

import { Wordmark } from "@/components/ui/wordmark"

/**
 * The frame both public pages share — a payment link and a profile link.
 *
 * On a phone, which is where these are opened, the page is the card: full
 * width, from the top, no border or margin of its own taking width from the
 * QR and the IBAN. From `sm` up it becomes the bordered card, centred.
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
		<main className="flex min-h-dvh justify-center sm:items-center sm:px-4 sm:py-10">
			<div className="anim-enter flex w-full flex-col bg-paper-50 sm:max-w-[540px] sm:overflow-hidden sm:rounded-card sm:border-2 sm:border-ink">
				<header className="flex items-center justify-between gap-3 border-b-2 border-ink bg-paper-200 px-5 py-4">
					<span className="text-callout font-bold">
						<Wordmark />
					</span>
					{aside}
				</header>

				<div className="flex-1">{children}</div>

				<p className="border-t-2 border-dashed border-paper-400 px-5 py-4 text-center text-xs leading-relaxed text-ink-600">
					{footer}
				</p>
			</div>
		</main>
	)
}
