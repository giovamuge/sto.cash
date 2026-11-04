import { Suspense } from "react"
import { getTranslations } from "next-intl/server"

import { PollIndicator } from "@/components/ui/page-header"
import { PollSkeleton } from "@/components/ui/skeleton"
import { formatAge } from "@/lib/age"
import { getIngestionStatus } from "@/lib/api/ingestion"

/**
 * "Is mail still arriving?", answered on every page.
 *
 * It reads the mailbox checkpoint, which only advances when a message was
 * actually processed — so this goes stale exactly when ingestion stalls, which
 * is the failure it exists to surface. A payment stuck on Pending looks
 * identical to one nobody has paid; this is the difference.
 */
export function PollStatus() {
	// The reading is a call of its own, and the title above it should not wait
	// for it.
	return (
		<Suspense fallback={<PollSkeleton />}>
			<PollReading />
		</Suspense>
	)
}

async function PollReading() {
	const t = await getTranslations("nav")
	const age = await getTranslations("age")
	const { lastIngestedAt } = await getIngestionStatus()

	return (
		<PollIndicator
			live={lastIngestedAt !== null}
			label={
				lastIngestedAt
					? t("lastMail", {
							age: formatAge(age, lastIngestedAt),
						})
					: t("noMailYet")
			}
		/>
	)
}
