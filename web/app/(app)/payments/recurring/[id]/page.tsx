import { notFound } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"
import { formatMoment, formatMoney } from "@/lib/format"
import { Detail, SectionNote } from "@/components/ui/section-parts"
import { SubmitButton } from "@/components/submit-button"

import { changeScheduleAction } from "@/app/(app)/payments/actions"
import { Ledger } from "@/app/(app)/payments/ledger"
import { ScheduleStatusBadge } from "@/app/(app)/payments/recurring/schedule-status"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { FormError, FormSuccess } from "@/components/ui/field"
import { ApiError } from "@/lib/api/client"
import { listPayoutAccounts } from "@/lib/api/payouts"
import {
	getSchedule,
	listScheduleOccurrences,
} from "@/lib/api/schedules"

/**
 * One recurring request: what it asks for, when next, and every instalment
 * issued so far — each an ordinary request with its own link, opened from the
 * list like any other.
 */
export default async function SchedulePage({
	params,
	searchParams,
}: {
	params: Promise<{ id: string }>
	searchParams: Promise<{ created?: string; failed?: string }>
}) {
	const t = await getTranslations("recurring")
	const format = await getFormatter()
	const [{ id }, { created, failed }] = await Promise.all([
		params,
		searchParams,
	])

	// The instalments need only the id, so they are read with the schedule,
	// not after it. An unknown schedule has no instalments either: a 404 from
	// either read is the same answer.
	const [schedule, occurrences, accounts] = await Promise.all([
		getSchedule(id),
		listScheduleOccurrences(id),
		listPayoutAccounts().catch(() => []),
	]).catch((error) => {
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})

	const amount = formatMoney(
		format,
		schedule.amount,
		schedule.currency,
	)
	const date = (value: string) =>
		formatMoment(format, value, "long")

	return (
		<>
			<PageHeader
				title={schedule.description ?? t("untitled")}
				subtitle={[
					amount,
					t(`every.${schedule.frequency}`),
					schedule.payerName,
				]
					.filter(Boolean)
					.join(" · ")}
				aside={
					<ScheduleStatusBadge status={schedule.status} />
				}
			/>
			<PageBody>
				<div>
					<ButtonLink
						href="/payments/recurring"
						variant="outline"
						size="sm"
					>
						← {t("title")}
					</ButtonLink>
				</div>

				<FormError
					messageKey={failed ? "common.genericError" : null}
				/>
				{created ? (
					<FormSuccess>
						✓{" "}
						{occurrences.length > 0
							? t("createdIssued")
							: t("createdLater", {
									date: date(
										schedule.nextDueDate ??
											schedule.firstDueDate,
									),
								})}
					</FormSuccess>
				) : null}

				<Section title={t("plan").toUpperCase()}>
					<dl className="grid gap-x-6 gap-y-3 p-4 sm:grid-cols-3">
						<Detail label={t("nextDue")}>
							{schedule.nextDueDate
								? date(schedule.nextDueDate)
								: "—"}
						</Detail>
						<Detail label={t("progress")}>
							{schedule.occurrences
								? t("ofTotal", {
										done: schedule.generatedCount,
										total: schedule.occurrences,
									})
								: t("openEnded", {
										done: schedule.generatedCount,
									})}
						</Detail>
						<Detail label={t("emails")}>
							{schedule.payerEmail
								? t("emailsTo", {
										email: schedule.payerEmail,
									})
								: t("emailsOff")}
						</Detail>
					</dl>
					{schedule.status === "Ended" ? null : (
						<SectionNote
							as="div"
							inset
							className="flex flex-wrap gap-2"
						>
							<form action={changeScheduleAction}>
								<input
									type="hidden"
									name="id"
									value={schedule.id}
								/>
								<input
									type="hidden"
									name="change"
									value={
										schedule.status === "Active"
											? "pause"
											: "resume"
									}
								/>
								<SubmitButton
									variant="outline"
									size="sm"
								>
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
						</SectionNote>
					)}
				</Section>

				<Ledger payments={occurrences} accounts={accounts} />
			</PageBody>
		</>
	)
}
