import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { Avatar } from "@/components/ui/avatar"
import {
	BottomNav,
	SidebarNav,
	type NavLink,
} from "@/app/(app)/sidebar-nav"
import { SidebarToggle } from "@/app/(app)/sidebar-toggle"
import type { User } from "@/lib/api/types"
import { LogoMark } from "@/components/ui/wordmark"

export type NavCounts = {
	payments: number
	accounts: number
	mailboxes: number
	review: number
}

/**
 * The console's spine.
 *
 * Every destination carries its own count, which is what makes the sidebar a
 * status display rather than a menu: the review count is the one number an
 * owner must not miss, so it is the only one drawn in the alert colour, and
 * only while there is something in it.
 *
 * Wide screens get a white sidebar that collapses to icons (the shell's
 * `data-sidebar` attribute drives the width, the server reads the cookie so
 * there is no flash); below the `nav` breakpoint it gives way to a floating
 * tab bar.
 */
export async function Sidebar({
	user,
	counts,
	open,
}: {
	user: User
	counts: NavCounts
	open: boolean
}) {
	const t = await getTranslations("nav")

	const who = user.displayName || user.email

	const links: NavLink[] = [
		{ href: "/", label: t("home"), icon: "home" },
		{
			href: "/payments",
			label: t("payments"),
			icon: "requests",
			count: counts.payments,
			badge: counts.review,
		},
		{
			href: "/payout-methods",
			label: t("payoutMethods"),
			icon: "accounts",
			count: counts.accounts,
		},
		{
			href: "/link",
			label: t("link"),
			icon: "link",
			// The phone's bar is full; Home opens it.
			desktopOnly: true,
		},
		{
			href: "/inbox",
			label: t("inbox"),
			icon: "inbox",
			count: counts.mailboxes,
		},
		{
			href: "/review",
			label: t("review"),
			icon: "review",
			count: counts.review,
			alert: true,
			desktopOnly: true,
		},
		{ href: "/settings", label: t("settings"), icon: "settings" },
	]

	return (
		<>
			<BottomNav links={links} label={t("menu")} />

			<aside
				id="app-sidebar"
				className="hidden flex-col gap-4.5 border-r-2 border-ink bg-paper-50 px-3 py-4 nav:sticky nav:top-0 nav:flex nav:h-dvh"
			>
				<Link
					href="/"
					aria-label="sto.cash"
					className="flex min-h-8.5 items-center gap-2.5 px-1 no-underline hover:text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink"
				>
					<LogoMark className="h-8 w-8" />
					<span className="nav-label text-display-xs font-bold leading-none tracking-display">
						sto.cash
					</span>
				</Link>

				<SidebarNav links={links} label={t("menu")} />

				<div className="mt-auto flex flex-col gap-2 border-t-1.5 border-paper-300 pt-3">
					<Link
						href="/settings"
						aria-label={t("profile")}
						className="nav-item relative flex items-center gap-2.5 rounded-tile border-2 border-transparent p-1.5 no-underline hover:border-ink hover:text-ink focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ink"
					>
						<Avatar name={who} size="xs" />
						<span className="nav-label min-w-0">
							<span className="block truncate text-meta font-bold">
								{who}
							</span>
							<span className="block truncate text-xs text-ink-600">
								{user.email}
							</span>
						</span>
						<span aria-hidden="true" className="nav-tip">
							{who}
						</span>
					</Link>
					<SidebarToggle
						initialOpen={open}
						collapseLabel={t("collapse")}
						expandLabel={t("expand")}
					/>
				</div>
			</aside>
		</>
	)
}
