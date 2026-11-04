import { getFormatter, getTranslations } from "next-intl/server"

import { LoadFailed } from "@/components/ui/load-failed"
import { Section } from "@/components/ui/section"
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
	const format = await getFormatter()

	const events = await pending

	return (
		<Section
			title={t("title").toUpperCase()}
			aside={
				<span className="font-medium text-ink-600">
					{events?.length}
				</span>
			}
		>
			{events === null ? (
				<LoadFailed />
			) : events.length === 0 ? (
				<p className="px-4 py-6 text-center text-xs text-ink-600">
					{t("empty")}
				</p>
			) : (
				<ol>
					{events.map((event, index) => (
						<li
							key={`${event.occurredAt}-${index}`}
							className="flex flex-wrap items-baseline gap-x-3 border-b border-paper-300 px-4 py-2.5 text-xs last:border-b-0"
						>
							<span className="font-bold">
								{t(event.kind)}
								{event.method
									? ` — ${t(event.method)}`
									: ""}
							</span>
							<time
								dateTime={event.occurredAt}
								className="font-mono text-xs text-ink-600"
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

			<p className="border-t-2 border-dashed border-paper-400 px-4 py-2.5 text-xs text-ink-600">
				{t("hint")}
			</p>
		</Section>
	)
}
