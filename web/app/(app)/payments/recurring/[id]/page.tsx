import { notFound } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"

import { changeScheduleAction } from "@/app/(app)/payments/actions"
import { CheckMark } from "@/app/(app)/payments/check-mark"
import { Ledger } from "@/app/(app)/payments/ledger"
import { Panel } from "@/app/(app)/payments/panel"
import { ScheduleStatusBadge } from "@/app/(app)/payments/recurring/schedule-status"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { SubmitButton } from "@/components/submit-button"
import { FormError } from "@/components/ui/field"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { ApiError } from "@/lib/api/client"
import { listPayoutAccounts } from "@/lib/api/payouts"
import {
	getSchedule,
	listScheduleOccurrences,
} from "@/lib/api/schedules"
import { formatMoment, formatMoney } from "@/lib/format"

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
	const title =
		schedule.payerName ?? schedule.description ?? t("untitled")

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
		<>
			<PageHeader
				title={title}
				back={{
					href: "/payments/recurring",
					label: t("title"),
				}}
			/>
			<PageBody>
				<FormError
					messageKey={failed ? "common.genericError" : null}
				/>
				{created ? (
					<p
						role="status"
						className="flex items-center gap-2.5 font-bold"
					>
						<CheckMark />
						{occurrences.length > 0
							? t("createdIssued")
							: t("createdLater", {
									date: date(
										schedule.nextDueDate ??
											schedule.firstDueDate,
									),
								})}
					</p>
				) : null}

				<Panel
					srTitle={t("plan")}
					className="px-5 pb-3.5 pt-5"
				>
					<div className="flex flex-wrap items-end justify-between gap-2.5">
						<div>
							<p className="text-display-xl font-bold leading-tight tracking-display tabular-nums">
								{amount}
							</p>
							<p className="mt-1.5 flex items-center gap-2 text-body">
								<ScheduleStatusBadge
									status={schedule.status}
								/>
								<span className="text-ink-600">
									·{" "}
									{t(`every.${schedule.frequency}`)}
									{schedule.description &&
									schedule.payerName
										? ` · ${schedule.description}`
										: ""}
								</span>
							</p>
						</div>
						{schedule.status === "Ended" ? null : (
							<div className="flex flex-wrap items-center gap-2.5">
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
											schedule.status ===
											"Active"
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
							</div>
						)}
					</div>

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

					<section
						aria-labelledby="instalments-title"
						className="mt-4"
					>
						<h2
							id="instalments-title"
							className="pb-2 text-title font-bold"
						>
							{t("instalments")}
						</h2>
						<Ledger
							payments={occurrences}
							accounts={accounts}
							empty={t("noInstalments")}
						/>
					</section>
				</Panel>
			</PageBody>
		</>
	)
}
