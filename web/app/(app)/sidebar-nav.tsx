"use client"

import Link from "next/link"
import { usePathname } from "next/navigation"

import { cn } from "@/lib/cn"

export type NavLink = {
	href: string
	label: string
	count?: number
	/** Draws the count in the alert colour while it is non-zero. */
	alert?: boolean
}

/**
 * The only reason this is a client component: which entry is current depends on
 * the URL, and the layout that renders it is shared across every page, so it
 * cannot be told from above. Labels and counts are resolved on the server and
 * arrive as plain strings and numbers.
 */
export function SidebarNav({ links }: { links: readonly NavLink[] }) {
	const pathname = usePathname()

	return (
		<nav className="flex flex-col">
			{links.map((link) => {
				const active =
					pathname === link.href ||
					pathname.startsWith(`${link.href}/`)

				return (
					<Link
						key={link.href}
						href={link.href}
						aria-current={active ? "page" : undefined}
						className={cn(
							"press flex items-center justify-between border-b-2 border-ink px-5 py-3.5 text-xs font-semibold tracking-[0.04em] no-underline last:border-b-3",
							active
								? "bg-ink text-paper-100 hover:bg-ink hover:text-paper-100"
								: "bg-transparent text-ink hover:bg-honey hover:text-ink",
						)}
					>
						<span>{link.label}</span>
						{link.count === undefined ? null : (
							<span
								className={cn(
									"tabular-nums",
									link.alert && link.count > 0
										? active
											? "font-bold text-honey"
											: "font-bold text-ember-600"
										: "font-medium opacity-70",
								)}
							>
								{link.count}
							</span>
						)}
					</Link>
				)
			})}
		</nav>
	)
}
