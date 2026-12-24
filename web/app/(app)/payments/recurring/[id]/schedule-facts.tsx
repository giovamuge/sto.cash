import { getFormatter, getTranslations } from "next-intl/server"

import { formatMoment } from "@/lib/format"
import type { Schedule } from "@/lib/api/schedules"

/** When it is due next, how far along it is, and who is written to. */
export async function ScheduleFacts({
	schedule,
}: {
	schedule: Schedule
}) {
	const t = await getTranslations("recurring")
	const format = await getFormatter()
	const date = (value: string) =>
		formatMoment(format, value, "long")

	const facts = [
		{
			key: "nextDue",
			label: t("nextDue"),
			value: schedule.nextDueDate
				? date(schedule.nextDueDate)
				: "—",
		},
		{
			key: "progress",
			label: t("progress"),
			value: schedule.occurrences
				? t("ofTotal", {
						done: schedule.generatedCount,
						total: schedule.occurrences,
					})
				: t("openEnded", { done: schedule.generatedCount }),
		},
		{
			key: "emails",
			label: t("emails"),
			value: schedule.payerEmail
				? t("emailsTo", { email: schedule.payerEmail })
				: t("emailsOff"),
		},
	]

	return (
		<dl className="mt-4.5 border-t-2 border-ink pt-1.5">
			{facts.map((fact) => (
				<div
					key={fact.key}
					className="flex items-center gap-3 border-b-1.5 border-paper-300 py-2.5"
				>
					<dt className="w-24 shrink-0 text-meta text-ink-600">
						{fact.label}
					</dt>
					<dd className="min-w-0 flex-1 text-meta font-semibold">
						{fact.value}
					</dd>
				</div>
			))}
		</dl>
	)
}
