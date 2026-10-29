import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { signOutAction } from "@/app/(app)/actions"
import {
	BottomNav,
	SidebarNav,
	type NavLink,
} from "@/app/(app)/sidebar-nav"
import { LanguageSwitcher } from "@/components/language-switcher"
import { SubmitButton } from "@/components/submit-button"
import type { User } from "@/lib/api/types"
import { Wordmark } from "@/components/ui/wordmark"

export type NavCounts = {
	payments: number
	accounts: number
	sources: number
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
 */
export async function Sidebar({
	user,
	counts,
}: {
	user: User
	counts: NavCounts
}) {
	const t = await getTranslations("nav")

	const initial = (
		user.displayName?.trim().charAt(0) ||
		user.email.charAt(0) ||
		"?"
	).toUpperCase()

	const links: NavLink[] = [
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
		{ href: "/link", label: t("link"), icon: "link" },
		{
			href: "/email",
			label: t("email"),
			icon: "email",
			count: counts.mailboxes,
			// The phone's bar is full; the banks page links here.
			desktopOnly: true,
		},
		{
			href: "/banks",
			label: t("banks"),
			icon: "banks",
			count: counts.sources,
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
			<header className="flex items-center justify-between gap-3 border-b-3 border-ink bg-paper-200 px-4 py-3 md:hidden">
				<Link
					href="/payments"
					className="text-display-xs font-bold leading-none tracking-display no-underline"
				>
					<Wordmark />
				</Link>
				<Link
					href="/settings"
					aria-label={t("settings")}
					className="flex h-8.5 w-8.5 items-center justify-center rounded-full border-2 border-ink bg-ember text-xs font-bold text-white no-underline"
				>
					{initial}
				</Link>
			</header>

			<BottomNav links={links} />

			<aside className="hidden flex-col border-r-3 border-ink bg-paper-200 md:sticky md:top-0 md:flex md:h-dvh">
				<div className="border-b-3 border-ink px-5 pb-4.5 pt-5.5">
					<Link
						href="/payments"
						className="block text-display-sm font-bold leading-none tracking-display no-underline"
					>
						<Wordmark />
					</Link>
					<p className="mt-2.5 text-2xs uppercase tracking-eyebrow text-ink-600">
						{t("tagline")}
					</p>

					<Link
						href="/settings"
						className="press mt-3.5 flex w-full items-center gap-2 rounded-tile border-2 border-ink bg-paper-50 px-2.5 py-2 no-underline hover:bg-honey"
					>
						<span className="flex h-7.5 w-7.5 shrink-0 items-center justify-center rounded-full bg-ember text-xs font-bold text-white">
							{initial}
						</span>
						<span className="min-w-0 overflow-hidden">
							<span className="block truncate text-xs font-bold">
								{user.displayName || user.email}
							</span>
							<span className="block truncate text-xs text-ink-600">
								{user.email}
							</span>
						</span>
					</Link>
				</div>

				<SidebarNav links={links} />

				<div className="mt-auto flex items-center justify-between gap-2 border-t-3 border-ink px-5 py-3.5">
					<LanguageSwitcher />
					<form action={signOutAction}>
						<SubmitButton
							variant="outline"
							title={t("signOut")}
							aria-label={t("signOut")}
							className="h-8.5 w-8.5 px-0 text-lead tracking-normal hover:border-ember-600 hover:bg-ember-600 hover:text-paper-50"
						>
							⏻
						</SubmitButton>
					</form>
				</div>
			</aside>
		</>
	)
}
