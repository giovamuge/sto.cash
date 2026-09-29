"use client"

import Link from "next/link"
import { usePathname } from "next/navigation"

import { NavIcon, type NavIconName } from "@/components/ui/nav-icon"
import { cn } from "@/lib/cn"

export type NavLink = {
	href: string
	label: string
	icon: NavIconName
	count?: number
	/** Draws the count in the alert colour while it is non-zero. */
	alert?: boolean
	/** Left out of the phone's bar, which has room for five. */
	desktopOnly?: boolean
	/** An alert shown on the phone's bar instead of the count. */
	badge?: number
}

/**
 * The only reason these are client components: which entry is current depends
 * on the URL, and the layout that renders them is shared across every page, so
 * it cannot be told from above. Labels and counts are resolved on the server
 * and arrive as plain strings and numbers.
 */
function useIsActive() {
	const pathname = usePathname()
	return (href: string) =>
		pathname === href || pathname.startsWith(`${href}/`)
}

export function SidebarNav({ links }: { links: readonly NavLink[] }) {
	const isActive = useIsActive()

	return (
		<nav className="flex flex-col">
			{links.map((link) => {
				const active = isActive(link.href)

				return (
					<Link
						key={link.href}
						href={link.href}
						aria-current={active ? "page" : undefined}
						className={cn(
							"press flex items-center gap-3 border-b-2 border-ink px-5 py-3.5 text-xs font-semibold tracking-[0.04em] no-underline last:border-b-3",
							active
								? "bg-ink text-paper-100 hover:bg-ink hover:text-paper-100"
								: "bg-transparent text-ink hover:bg-honey hover:text-ink",
						)}
					>
						<NavIcon
							name={link.icon}
							className="h-4 w-4"
						/>
						<span className="flex-1">{link.label}</span>
						<Count link={link} active={active} />
					</Link>
				)
			})}
		</nav>
	)
}

/**
 * The phone's navigation: a bar at the bottom, where the thumb already is.
 * The sidebar stacked above the page used to push every screen's content
 * below the fold before a single payment was visible.
 */
export function BottomNav({ links }: { links: readonly NavLink[] }) {
	const isActive = useIsActive()

	return (
		<nav className="fixed inset-x-0 bottom-0 z-40 grid grid-cols-5 border-t-3 border-ink bg-paper-200 pb-[env(safe-area-inset-bottom)] md:hidden">
			{links
				.filter((link) => !link.desktopOnly)
				.map((link) => {
					const active = isActive(link.href)

					return (
						<Link
							key={link.href}
							href={link.href}
							aria-current={active ? "page" : undefined}
							className={cn(
								"relative flex flex-col items-center gap-1 px-1 py-2 text-[10px] font-bold no-underline",
								active
									? "bg-ink text-paper-100"
									: "text-ink",
							)}
						>
							<NavIcon name={link.icon} />
							<span className="max-w-full truncate">
								{link.label}
							</span>
							{link.badge ? (
								<span className="absolute right-[22%] top-1 min-w-4 rounded-full border-2 border-ink bg-ember-600 px-1 text-center text-[9px] leading-3 text-paper-50">
									{link.badge}
								</span>
							) : null}
						</Link>
					)
				})}
		</nav>
	)
}

function Count({ link, active }: { link: NavLink; active: boolean }) {
	if (link.count === undefined) {
		return null
	}

	return (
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
	)
}
