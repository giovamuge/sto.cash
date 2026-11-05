import { getTranslations } from "next-intl/server"

import {
	EmptyState,
	SectionNote,
	SectionRow,
} from "@/components/ui/section-parts"
import { DateTime } from "@/components/date-time"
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
				<EmptyState compact>{t("empty")}</EmptyState>
			) : (
				<ol>
					{events.map((event, index) => (
						<SectionRow
							as="li"
							key={`${event.occurredAt}-${index}`}
							className="flex flex-wrap items-baseline gap-x-3 py-2.5 text-xs"
						>
							<span className="font-bold">
								{t(event.kind)}
								{event.method
									? ` — ${t(event.method)}`
									: ""}
							</span>
							<DateTime
								value={event.occurredAt}
								className="font-mono text-xs text-ink-600"
							/>
						</SectionRow>
					))}
				</ol>
			)}

			<SectionNote>{t("hint")}</SectionNote>
		</Section>
	)
}
