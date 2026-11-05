import { getTranslations } from "next-intl/server"

import { Messages } from "@/components/messages"
import { Wordmark } from "@/components/ui/wordmark"

export default async function AuthLayout({
	children,
}: {
	children: React.ReactNode
}) {
	const t = await getTranslations("app")

	return (
		<div className="flex min-h-dvh flex-col">
			<header className="border-b-2 border-ink bg-paper-50 px-5 py-3">
				<span className="text-title font-bold tracking-display">
					<Wordmark />
				</span>
			</header>
			<main className="mx-auto flex w-full max-w-md flex-1 flex-col justify-center gap-6 px-4 py-10">
				<div>
					<h1 className="text-display font-bold tracking-display">
						{t("name")}
					</h1>
					<p className="mt-2 text-body text-ink-600">
						{t("tagline")}
					</p>
				</div>
				<Messages namespaces={["common", "auth"]}>
					{children}
				</Messages>
			</main>
			<footer className="border-t-2 border-ink bg-paper-250 px-5 py-3.5 text-xs text-ink-700">
				{t("name")}
			</footer>
		</div>
	)
}
