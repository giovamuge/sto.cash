import { getTranslations } from "next-intl/server"

import { Badge } from "@/components/ui/badge"
import type { Schedule } from "@/lib/api/schedules"

const TONE: Record<Schedule["status"], string> = {
	Active: "bg-moss text-paper-50",
	Paused: "bg-honey text-ink",
	Ended: "bg-ink text-paper-100",
}

export async function ScheduleStatusBadge({
	status,
}: {
	status: Schedule["status"]
}) {
	const t = await getTranslations("recurring")
	return (
		<Badge className={TONE[status]}>
			{t(`status.${status}`).toUpperCase()}
		</Badge>
	)
}
