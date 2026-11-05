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
		href === "/"
			? pathname === "/"
			: pathname === href || pathname.startsWith(`${href}/`)
}

/** The red dot on an icon: something here needs a person. */
function Dot({ className }: { className?: string }) {
	return (
		<span
			aria-hidden="true"
			className={cn(
				"absolute -right-1 -top-1 h-3 w-3 rounded-full border-2 border-paper-50 bg-ember-dot",
				className,
			)}
		/>
	)
}

export function SidebarNav({
	links,
	label,
}: {
	links: readonly NavLink[]
	label: string
}) {
	const isActive = useIsActive()

	return (
		<nav aria-label={label} className="flex flex-col gap-1">
			{links.map((link) => {
				const active = isActive(link.href)
				const alerting = link.alert && (link.count ?? 0) > 0

				return (
					<Link
						key={link.href}
						href={link.href}
						aria-label={
							alerting
								? `${link.label} (${link.count})`
								: link.label
						}
						aria-current={active ? "page" : undefined}
						className={cn(
							"nav-item relative flex items-center gap-2.5 rounded-tile border-2 p-1.5 text-body no-underline hover:text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink",
							active
								? "border-ink bg-honey font-bold"
								: "border-transparent font-semibold hover:border-paper-500",
						)}
					>
						<span className="relative flex h-7 w-7 shrink-0">
							<NavIcon name={link.icon} className="h-7 w-7" />
							{alerting ? (
								<Dot className="hidden [[data-sidebar=closed]_&]:block" />
							) : null}
						</span>
						<span className="nav-label flex-1">{link.label}</span>
						<Count link={link} />
						<span aria-hidden="true" className="nav-tip">
							{link.label}
						</span>
					</Link>
				)
			})}
		</nav>
	)
}

/**
 * The phone's navigation: a bar floating above the page's bottom edge, where
 * the thumb already is. It replaces the sidebar below the `nav` breakpoint.
 */
export function BottomNav({
	links,
	label,
}: {
	links: readonly NavLink[]
	label: string
}) {
	const isActive = useIsActive()

	return (
		<nav
			aria-label={label}
			className="fixed inset-x-3 bottom-3 z-40 mb-[env(safe-area-inset-bottom)] flex gap-1 rounded-tabbar border-2 border-ink bg-paper-50 p-1.5 nav:hidden"
		>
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
								"flex min-w-0 flex-1 flex-col items-center gap-0.5 rounded-tile px-0.5 py-1.5 text-xs no-underline hover:text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink",
								active
									? "bg-honey font-bold"
									: "font-semibold",
							)}
						>
							<span className="relative flex">
								<NavIcon
									name={link.icon}
									className="h-6.5 w-6.5"
								/>
								{link.badge ? <Dot /> : null}
							</span>
							<span className="max-w-full truncate">
								{link.label}
							</span>
							{link.badge ? (
								<span className="sr-only">
									{link.badge}
								</span>
							) : null}
						</Link>
					)
				})}
		</nav>
	)
}

function Count({ link }: { link: NavLink }) {
	if (link.count === undefined) {
		return null
	}

	const alerting = link.alert && link.count > 0

	return (
		<span
			className={cn(
				"nav-extra flex h-5 min-w-5 items-center justify-center rounded-full px-1.5 text-xs font-bold tabular-nums",
				alerting
					? "bg-ember text-paper-50"
					: "bg-paper-200 text-ink-700",
			)}
		>
			{link.count}
		</span>
	)
}
