import { getTranslations } from "next-intl/server"

import { DetailBlock } from "@/app/(app)/payments/[id]/detail-block"
import { DateTime } from "@/components/date-time"
import { LoadFailed } from "@/components/ui/load-failed"
import type { PaymentLinkEvent } from "@/lib/api/payments"

/**
 * What happened on the payment's public link, for the owner.
 *
 * Deliberately thin: every event is a kind and a timestamp, because that is
 * all that is recorded. The payer never agreed to be observed, so there is no
 * device, no location and no identity to show — and the hint says so, rather
 * than leaving the reader to assume the data is being withheld.
 */
export async function PaymentActivity({
	events: pending,
}: {
	/** Started with the page; null when it could not be read. */
	events: Promise<PaymentLinkEvent[] | null>
}) {
	const t = await getTranslations("activity")
	const events = await pending

	return (
		<DetailBlock title={t("title")}>
			{events === null ? (
				<LoadFailed />
			) : events.length === 0 ? (
				<p className="text-meta text-ink-600">{t("empty")}</p>
			) : (
				<ol>
					{events.map((event, index) => (
						<li
							key={`${event.occurredAt}-${index}`}
							className="flex flex-wrap items-baseline gap-x-3 border-b-1.5 border-paper-300 py-2 text-meta last:border-b-0"
						>
							<span className="font-bold">
								{t(event.kind)}
								{event.method
									? ` — ${t(event.method)}`
									: ""}
							</span>
							<DateTime
								value={event.occurredAt}
								className="font-mono text-ink-600"
							/>
						</li>
					))}
				</ol>
			)}
			<p className="mt-2 text-meta text-ink-600">{t("hint")}</p>
		</DetailBlock>
	)
}
