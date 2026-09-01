import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { signOutAction } from "@/app/(app)/actions"
import { SidebarNav } from "@/app/(app)/sidebar-nav"
import { LanguageSwitcher } from "@/components/language-switcher"
import type { User } from "@/lib/api/types"

export type NavCounts = {
	payments: number
	accounts: number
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

	return (
		<aside className="flex flex-col border-b-3 border-ink bg-paper-200 md:border-b-0 md:border-r-3">
			<div className="border-b-3 border-ink px-5 pb-[18px] pt-[22px]">
				<Link
					href="/payments"
					className="block text-[26px] font-bold leading-none tracking-[-0.02em] no-underline"
				>
					sto<span className="text-ember">.cash</span>
				</Link>
				<p className="mt-2.5 text-[10px] uppercase tracking-[0.14em] text-ink-600">
					{t("tagline")}
				</p>

				<Link
					href="/settings"
					className="press mt-3.5 flex w-full items-center gap-2 rounded-[14px] border-2 border-ink bg-paper-50 px-2.5 py-2 no-underline hover:bg-honey"
				>
					<span className="flex h-[30px] w-[30px] shrink-0 items-center justify-center rounded-full bg-ember text-xs font-bold text-white">
						{initial}
					</span>
					<span className="min-w-0 overflow-hidden">
						<span className="block truncate text-xs font-bold">
							{user.displayName || user.email}
						</span>
						<span className="block truncate text-[10px] text-ink-600">
							{user.email}
						</span>
					</span>
				</Link>
			</div>

			<SidebarNav
				links={[
					{
						href: "/payments",
						label: t("payments"),
						count: counts.payments,
					},
					{
						href: "/payout-methods",
						label: t("payoutMethods"),
						count: counts.accounts,
					},
					{
						href: "/review",
						label: t("review"),
						count: counts.review,
						alert: true,
					},
					{ href: "/settings", label: t("settings") },
				]}
			/>

			<div className="mt-auto flex items-center justify-between gap-2 border-t-3 border-ink px-5 py-3.5">
				<LanguageSwitcher />
				<div className="flex gap-2">
					<Link
						href="/settings"
						title={t("settings")}
						aria-label={t("settings")}
						className="press-sm flex h-[34px] w-[34px] items-center justify-center rounded-full border-2 border-ink text-[15px] no-underline hover:bg-honey"
					>
						⚙
					</Link>
					<form action={signOutAction}>
						<button
							type="submit"
							title={t("signOut")}
							aria-label={t("signOut")}
							className="press-sm flex h-[34px] w-[34px] items-center justify-center rounded-full border-2 border-ink text-[15px] transition-colors hover:border-ember-600 hover:bg-ember-600 hover:text-paper-50"
						>
							⏻
						</button>
					</form>
				</div>
			</div>
		</aside>
	)
}
