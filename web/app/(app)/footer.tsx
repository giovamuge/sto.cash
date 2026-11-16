import { Suspense } from "react"
import { getTranslations } from "next-intl/server"

import { formatAge } from "@/lib/age"
import { getIngestionStatus } from "@/lib/api/ingestion"

/**
 * The console's foot: whether mail is still arriving, and the copyright.
 *
 * The reading is the mailbox checkpoint, which only advances when a message
 * was actually processed — so it goes stale exactly when ingestion stalls, the
 * failure it exists to surface. A payment stuck on Pending looks identical to
 * one nobody has paid; this is the difference.
 */
export function Footer() {
	return (
		<footer className="mt-auto flex flex-wrap items-center justify-between gap-x-5 gap-y-2 border-t-2 border-ink bg-paper-250 px-6 py-3.5 text-xs text-ink-700">
			<Suspense fallback={<Reading live={false} label="" />}>
				<LastMail />
			</Suspense>
			<span>© {new Date().getFullYear()} sto.cash</span>
		</footer>
	)
}

async function LastMail() {
	const t = await getTranslations("nav")
	const age = await getTranslations("age")
	const { lastIngestedAt } = await getIngestionStatus()

	return (
		<Reading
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

function Reading({ live, label }: { live: boolean; label: string }) {
	return (
		<span className="flex items-center gap-2">
			<span
				aria-hidden="true"
				className={`inline-block h-2 w-2 rounded-full border-1.5 border-ink ${
					live ? "anim-blink bg-moss" : "bg-paper-500"
				}`}
			/>
			{label}
		</span>
	)
}
