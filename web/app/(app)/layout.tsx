import Link from "next/link"
import { cookies } from "next/headers"
import { redirect } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { Footer } from "@/app/(app)/footer"
import { Sidebar } from "@/app/(app)/sidebar"
import {
	SIDEBAR_CLOSED,
	SIDEBAR_COOKIE,
} from "@/app/(app)/sidebar-state"
import { ServiceUnavailable } from "@/app/(app)/service-unavailable"
import { SESSION_EXPIRED } from "@/lib/session"
import { ApiError, ApiUnavailableError } from "@/lib/api/client"
import { me } from "@/lib/api/auth"
import { getSummary } from "@/lib/api/summary"

export default async function AppLayout({
	children,
}: {
	children: React.ReactNode
}) {
	// The sidebar's counts do not depend on who the user is (the API tells
	// them apart by the token), so they start with the session check rather
	// than after it. They are counted by the API, not by downloading lists.
	// Failure is swallowed: a broken count must not take down the page it
	// decorates.
	const summary = getSummary().catch(() => null)
	const [verify, nav] = await Promise.all([
		getTranslations("auth.verifyEmail"),
		getTranslations("nav"),
	])

	// The proxy only checked that a cookie exists. This is where an
	// expired or revoked token is actually discovered, on the first call the
	// page makes — which is the earliest point the API can be consulted.
	let user
	try {
		user = await me()
	} catch (error) {
		if (error instanceof ApiError && error.isUnauthorized) {
			// Marked expired so the proxy lets this through: the cookie is
			// still set and cannot be cleared from here, so without it the
			// two would redirect to each other until the browser gave up.
			redirect(`/signin?${SESSION_EXPIRED}=1`)
		}

		// The API being unreachable is not the same as the session being
		// rejected, and must not be treated as one — signing someone out
		// every time the API restarts would be worse than the outage.
		if (error instanceof ApiUnavailableError) {
			return <ServiceUnavailable />
		}

		throw error
	}

	const counts = await summary
	const sidebarOpen =
		(await cookies()).get(SIDEBAR_COOKIE)?.value !== SIDEBAR_CLOSED

	return (
		<div
			data-sidebar={sidebarOpen ? "open" : "closed"}
			className="grid min-h-dvh grid-cols-1 nav:grid-cols-[248px_1fr] nav:data-[sidebar=closed]:grid-cols-[76px_1fr]"
		>
			{/* First in the tab order, so a keyboard user can pass the sidebar. */}
			<a href="#content" className="skip-link">
				{nav("skipToContent")}
			</a>
			<Sidebar
				user={user}
				counts={{
					payments: counts?.payments ?? 0,
					accounts: counts?.payoutAccounts ?? 0,
					mailboxes: counts?.connectedMailboxes ?? 0,
					review: counts?.needingReview ?? 0,
				}}
				open={sidebarOpen}
			/>

			<main
				id="content"
				tabIndex={-1}
				className="flex min-h-dvh min-w-0 flex-col pb-24 outline-none nav:pb-0"
			>
				{user.emailVerified ? null : (
					<div className="border-b-2 border-ink bg-honey px-6 py-2.5 text-center text-body font-bold">
						{verify("banner")}{" "}
						<Link href="/verify-email">
							{verify("resend")}
						</Link>
					</div>
				)}

				{children}

				<Footer />
			</main>
		</div>
	)
}
