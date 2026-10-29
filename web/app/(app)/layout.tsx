import Link from "next/link"
import { redirect } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { Sidebar } from "@/app/(app)/sidebar"
import { Messages } from "@/components/messages"
import { ServiceUnavailable } from "@/app/(app)/service-unavailable"
import { SESSION_EXPIRED } from "@/lib/session"
import { ApiError, ApiUnavailableError } from "@/lib/api/client"
import { me } from "@/lib/api/auth"
import { listPayments } from "@/lib/api/payments"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"

export default async function AppLayout({
	children,
}: {
	children: React.ReactNode
}) {
	const verify = await getTranslations("auth.verifyEmail")
	const nav = await getTranslations("nav")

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

	// The sidebar counts what the pages below it list, and both reads are
	// deduplicated per request, so this costs no extra round trip. Failure is
	// swallowed: a broken count must not take down the page it decorates.
	const [payments, accounts, sources, mailboxes] =
		await Promise.all([
			listPayments().catch(() => []),
			listPayoutAccounts().catch(() => []),
			listNotificationSources().catch(() => []),
			listConnectedMailboxes().catch(() => []),
		])

	return (
		<div className="grid min-h-dvh grid-cols-1 md:grid-cols-[268px_1fr]">
			{/* First in the tab order, so a keyboard user can pass the sidebar. */}
			<a href="#content" className="skip-link">
				{nav("skipToContent")}
			</a>
			<Sidebar
				user={user}
				counts={{
					payments: payments.length,
					accounts: accounts.length,
					sources: sources.length,
					mailboxes: mailboxes.length,
					review: payments.filter(
						(payment) => payment.status === "NeedsReview",
					).length,
				}}
			/>

			<main
				id="content"
				tabIndex={-1}
				className="flex min-w-0 flex-col pb-20 outline-none md:pb-0"
			>
				{user.emailVerified ? null : (
					<div className="border-b-3 border-ink bg-honey px-6 py-2 text-center text-xs font-bold md:px-8">
						{verify("banner")}{" "}
						<Link href="/verify-email">
							{verify("resend")}
						</Link>
					</div>
				)}

				<Messages
					namespaces={[
						"common",
						"payments",
						"request",
						"banks",
						"connect",
						"email",
						"link",
						"payoutMethods",
						"settings",
						"routeError",
					]}
				>
					{children}
				</Messages>
			</main>
		</div>
	)
}
