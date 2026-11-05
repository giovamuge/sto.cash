"use client"

import { useState } from "react"

import { SIDEBAR_CLOSED, SIDEBAR_COOKIE } from "@/app/(app)/sidebar-state"

const YEAR_SECONDS = 365 * 24 * 60 * 60

/**
 * Collapses and expands the sidebar. The width itself is CSS keyed on the
 * `data-sidebar` attribute of the shell, so the toggle only has to flip that
 * attribute and remember the choice in a cookie for the next render. It is
 * the one client piece of the sidebar: reading and writing `document` needs
 * the browser.
 */
export function SidebarToggle({
	initialOpen,
	collapseLabel,
	expandLabel,
}: {
	initialOpen: boolean
	collapseLabel: string
	expandLabel: string
}) {
	const [open, setOpen] = useState(initialOpen)

	function toggle(event: React.MouseEvent<HTMLButtonElement>) {
		const next = !open
		setOpen(next)
		event.currentTarget
			.closest<HTMLElement>("[data-sidebar]")
			?.setAttribute("data-sidebar", next ? "open" : "closed")
		document.cookie = `${SIDEBAR_COOKIE}=${
			next ? "open" : SIDEBAR_CLOSED
		}; path=/; max-age=${YEAR_SECONDS}; samesite=lax`
	}

	const label = open ? collapseLabel : expandLabel

	return (
		<button
			type="button"
			onClick={toggle}
			aria-label={label}
			aria-expanded={open}
			aria-controls="app-sidebar"
			className="nav-item group/item relative flex w-full items-center gap-2.5 rounded-tile border-2 border-transparent px-2.5 py-1.5 text-meta font-semibold text-ink-600 hover:border-ink hover:text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink"
		>
			<span
				aria-hidden="true"
				className="w-5 shrink-0 text-center text-lead"
			>
				{open ? "«" : "»"}
			</span>
			<span className="nav-label">{collapseLabel}</span>
			<span aria-hidden="true" className="nav-tip">{label}</span>
		</button>
	)
}
