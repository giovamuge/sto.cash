import { getTranslations } from "next-intl/server"

import { changeScheduleAction } from "@/app/(app)/payments/status-actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { SubmitButton } from "@/components/submit-button"
import type { Schedule } from "@/lib/api/schedules"

/** Pause, resume or end a recurring request; nothing once it has ended. */
export async function ScheduleControls({
	schedule,
}: {
	schedule: Schedule
}) {
	const t = await getTranslations("recurring")

	if (schedule.status === "Ended") {
		return null
	}

	return (
		<div className="flex flex-wrap items-center gap-2.5">
			<form action={changeScheduleAction}>
				<input type="hidden" name="id" value={schedule.id} />
				<input
					type="hidden"
					name="change"
					value={
						schedule.status === "Active"
							? "pause"
							: "resume"
					}
				/>
				<SubmitButton variant="outline" size="sm">
					{schedule.status === "Active"
						? t("pause")
						: t("resume")}
				</SubmitButton>
			</form>
			<ConfirmSubmit
				action={changeScheduleAction}
				fields={{
					id: schedule.id,
					change: "end",
				}}
				label={t("end")}
				confirm={t("endConfirm")}
				keep={t("keep")}
			/>
		</div>
	)
}
