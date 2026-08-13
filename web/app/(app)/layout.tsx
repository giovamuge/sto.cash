import Link from "next/link"
import { redirect } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { LanguageSwitcher } from "@/components/language-switcher"
import { Messages } from "@/components/messages"
import { signOutAction } from "@/app/(app)/actions"
import { Button } from "@/components/ui/button"
import { ApiError } from "@/lib/api/client"
import { me } from "@/lib/api/auth"

export default async function AppLayout({
	children,
}: {
	children: React.ReactNode
}) {
	const t = await getTranslations("nav")
	const verify = await getTranslations("auth.verifyEmail")

	// The middleware only checked that a cookie exists. This is where an
	// expired or revoked token is actually discovered, on the first call the
	// page makes — which is the earliest point the API can be consulted.
	let user
	try {
		user = await me()
	} catch (error) {
		if (error instanceof ApiError && error.isUnauthorized) {
			redirect("/signin")
		}
		throw error
	}

	const links = [
		{ href: "/", label: t("dashboard") },
		{ href: "/payments", label: t("payments") },
		{ href: "/payout-methods", label: t("payoutMethods") },
		{ href: "/settings", label: t("settings") },
	]

	return (
		<div className="min-h-dvh">
			<header className="border-b-2 border-black bg-white">
				<div className="mx-auto flex max-w-5xl flex-wrap items-center gap-x-5 gap-y-2 px-4 py-3">
					<Link href="/" className="text-lg font-extrabold">
						sto.cash
					</Link>
					<nav className="flex flex-wrap gap-x-4 gap-y-1 text-sm font-semibold">
						{links.map((link) => (
							<Link
								key={link.href}
								href={link.href}
								className="hover:underline"
							>
								{link.label}
							</Link>
						))}
					</nav>
					<div className="ml-auto flex items-center gap-3">
						<LanguageSwitcher />
						<form action={signOutAction}>
							<Button
								type="submit"
								variant="ghost"
								size="sm"
							>
								{t("signOut")}
							</Button>
						</form>
					</div>
				</div>
			</header>

			{user.emailVerified ? null : (
				<div className="border-b-2 border-black bg-golden-bell-200 px-4 py-2 text-center text-sm font-semibold">
					{verify("banner")}{" "}
					<Link href="/verify-email" className="underline">
						{verify("resend")}
					</Link>
				</div>
			)}

			<main className="mx-auto max-w-5xl px-4 py-8">
				<Messages
					namespaces={[
						"common",
						"payments",
						"banks",
						"payoutMethods",
						"settings",
					]}
				>
					{children}
				</Messages>
			</main>
		</div>
	)
}
