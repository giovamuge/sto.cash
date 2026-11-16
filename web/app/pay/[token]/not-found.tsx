import { getTranslations } from "next-intl/server"

import { PublicCard } from "@/components/public-card"

/**
 * A payer opening a link that does not exist, or no longer does. Like the
 * outage page, it offers no way into the console: the only useful next step is
 * asking the sender for a new link.
 */
export default async function PayNotFound() {
	const t = await getTranslations("pay")

	return (
		<PublicCard footer={t("footer", { name: t("thePayee") })}>
			<div className="section-shell flex flex-col gap-2 p-6 text-center">
				<h1 className="text-display-xs font-bold tracking-display">
					{t("notFoundTitle")}
				</h1>
				<p className="text-sm text-ink-700">
					{t("notFoundBody")}
				</p>
			</div>
		</PublicCard>
	)
}
