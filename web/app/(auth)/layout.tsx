import { getTranslations } from "next-intl/server"

import { AuthHeaderLink } from "@/app/(auth)/header-link"
import { Messages } from "@/components/messages"
import { Wordmark } from "@/components/ui/wordmark"

/**
 * The frame of every page before sign-in: a white header with the logo and the
 * way to the other half of the journey, a centred card, and the promise in the
 * footer.
 */
export default async function AuthLayout({
	children,
}: {
	children: React.ReactNode
}) {
	const t = await getTranslations("auth.frame")

	return (
		<div className="flex min-h-dvh flex-col">
			<Messages namespaces={["common", "auth"]}>
				<header className="flex items-center justify-between gap-3 border-b-2 border-ink bg-paper-50 px-5 py-3">
					<span className="text-title font-bold tracking-display">
						<Wordmark />
					</span>
					<AuthHeaderLink />
				</header>
				<main className="flex flex-1 items-start justify-center px-4 py-10 sm:py-12">
					{children}
				</main>
			</Messages>
			<footer className="flex flex-wrap justify-between gap-x-4 gap-y-1.5 border-t-2 border-ink bg-paper-250 px-5 py-3.5 text-xs text-ink-700">
				<span>{t("promise")}</span>
				<span>
					{t("copyright", {
						year: new Date().getFullYear(),
					})}
				</span>
			</footer>
		</div>
	)
}
