import { getTranslations } from "next-intl/server"

import { Card } from "@/components/ui/card"

/**
 * An address that matches nothing, or a public page that called notFound().
 * Public, so it offers no way into the console.
 */
export default async function NotFound() {
	const t = await getTranslations("routeError")

	return (
		<main className="flex min-h-dvh items-center px-4">
			<Card className="mx-auto w-full max-w-lg space-y-2">
				<h1 className="text-display-xs font-bold tracking-display">
					{t("notFoundTitle")}
				</h1>
				<p className="text-sm text-ink-700">
					{t("notFoundBody")}
				</p>
			</Card>
		</main>
	)
}
