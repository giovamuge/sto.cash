import { getFormatter, getTranslations } from "next-intl/server"

import { Card, CardTitle } from "@/components/ui/card"
import { getPaymentActivity } from "@/lib/api/payments"

/**
 * What happened on the payment's public link, for the owner.
 *
 * Deliberately thin: every event is a kind and a timestamp, because that is
 * all that is recorded. The payer never agreed to be observed, so there is no
 * device, no location and no identity to show — and the hint says so, rather
 * than leaving the reader to assume the data is being withheld.
 */
export async function PaymentActivity({ id }: { id: string }) {
	const t = await getTranslations("activity")
	const format = await getFormatter()

	const events = await getPaymentActivity(id).catch(() => [])

	return (
		<Card className="space-y-3">
			<CardTitle>{t("title")}</CardTitle>

			{events.length === 0 ? (
				<p className="text-sm text-neutral-600">
					{t("empty")}
				</p>
			) : (
				<ol className="space-y-2">
					{events.map((event, index) => (
						<li
							key={`${event.occurredAt}-${index}`}
							className="flex flex-wrap items-baseline gap-x-3 border-l-4 border-black pl-3 text-sm"
						>
							<span className="font-semibold">
								{t(event.kind)}
								{event.method
									? ` — ${t(event.method)}`
									: ""}
							</span>
							<time
								dateTime={event.occurredAt}
								className="text-xs text-neutral-600"
							>
								{format.dateTime(
									new Date(event.occurredAt),
									{
										dateStyle: "medium",
										timeStyle: "short",
									},
								)}
							</time>
						</li>
					))}
				</ol>
			)}

			<p className="text-xs text-neutral-500">{t("hint")}</p>
		</Card>
	)
}
