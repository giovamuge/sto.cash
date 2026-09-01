"use client"

import { useState, type ReactNode } from "react"

import { cn } from "@/lib/cn"

export type MethodTab = {
	id: string
	label: string
	panel: ReactNode
}

/**
 * One payer, several ways to pay them. Only one at a time is on screen.
 *
 * Showing every method stacked was the previous behaviour and it reads as a
 * list of chores; the payer picks a method first in their head, so the page
 * should ask that question first too. Each panel is rendered on the server —
 * QR included — and simply hidden here, so switching tabs costs no request and
 * the markup a scanner needs is already in the document.
 */
export function MethodTabs({ tabs }: { tabs: readonly MethodTab[] }) {
	const [selected, setSelected] = useState(tabs[0]?.id)

	if (tabs.length === 0) {
		return null
	}

	return (
		<>
			{tabs.length > 1 ? (
				<div className="flex flex-wrap justify-center gap-2 px-6 pt-4">
					{tabs.map((tab) => (
						<button
							key={tab.id}
							type="button"
							aria-pressed={tab.id === selected}
							onClick={() => setSelected(tab.id)}
							className={cn(
								"press rounded-full border-2 border-ink px-4 py-2 text-xs font-bold",
								tab.id === selected
									? "bg-ink text-paper-100"
									: "bg-transparent text-ink hover:bg-honey",
							)}
						>
							{tab.label}
						</button>
					))}
				</div>
			) : null}

			{tabs.map((tab) =>
				tab.id === selected ? (
					<div key={tab.id} className="anim-pop">
						{tab.panel}
					</div>
				) : null,
			)}
		</>
	)
}
