import { getTranslations } from "next-intl/server"

import { Disclosure } from "@/components/ui/disclosure"

const TIERS = ["token", "iban", "window", "review"] as const

/**
 * Why a row is here rather than settled: the reconciliation rules in the order
 * they are tried, as a numbered list. A collapsible at the foot of the same
 * section, closed until someone wants to know.
 */
export async function HowWeMatch() {
	const t = await getTranslations("payments.review.precedence")

	return (
		<Disclosure title={t("title")}>
			<ol className="mb-2.5 flex list-decimal flex-col gap-1.5 pl-5 text-meta">
				{TIERS.map((tier) => (
					<li key={tier}>
						<strong>{t(`${tier}.title`)}.</strong>{" "}
						{t(`${tier}.body`)}
					</li>
				))}
			</ol>
		</Disclosure>
	)
}
