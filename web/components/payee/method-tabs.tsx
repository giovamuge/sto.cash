"use client"

import { useState, type ReactNode } from "react"

import { pillClasses, segmentedClasses } from "@/components/ui/pill"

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
				<div className={segmentedClasses("flex")}>
					{tabs.map((tab) => (
						<button
							key={tab.id}
							type="button"
							aria-pressed={tab.id === selected}
							onClick={() => setSelected(tab.id)}
							className={pillClasses({
								selected: tab.id === selected,
								className:
									"min-h-11 flex-1 px-4 py-0",
							})}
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
