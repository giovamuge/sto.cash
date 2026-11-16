import { getTranslations } from "next-intl/server"

import { StatusLabel, type StatusTone } from "@/components/ui/badge"
import type { Schedule } from "@/lib/api/schedules"

const TONE: Record<Schedule["status"], StatusTone> = {
	Active: "paid",
	Paused: "pending",
	Ended: "closed",
}

export async function ScheduleStatusBadge({
	status,
}: {
	status: Schedule["status"]
}) {
	const t = await getTranslations("recurring")
	return (
		<StatusLabel tone={TONE[status]}>
			{t(`status.${status}`)}
		</StatusLabel>
	)
}
