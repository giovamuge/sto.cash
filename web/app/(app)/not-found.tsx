import { getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"
import { Card } from "@/components/ui/card"

/**
 * A payment, schedule, account or mailbox id that does not exist, or no longer does. Kept
 * inside the console layout so the sidebar is still there to leave by.
 */
export default async function NotFound() {
	const t = await getTranslations("routeError")

	return (
		<div className="px-6 md:px-8">
			<Card className="mx-auto my-10 w-full max-w-lg space-y-5">
				<div className="space-y-2">
					<h1 className="text-display-xs font-extrabold">
						{t("notFoundTitle")}
					</h1>
					<p className="text-sm text-ink-700">
						{t("notFoundBody")}
					</p>
				</div>
				<ButtonLink href="/payments" variant="outline">
					{t("home")}
				</ButtonLink>
			</Card>
		</div>
	)
}
