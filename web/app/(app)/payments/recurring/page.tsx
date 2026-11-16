import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { Panel } from "@/app/(app)/payments/panel"
import { ScheduleStatusBadge } from "@/app/(app)/payments/recurring/schedule-status"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { EmptyState, RowIcon } from "@/components/ui/section-parts"
import { listSchedules } from "@/lib/api/schedules"
import { formatMoment, formatMoney } from "@/lib/format"

/** Every recurring request, with what it asks for and when it next falls due. */
export default async function RecurringPage() {
	const t = await getTranslations("recurring")
	const format = await getFormatter()
	const schedules = await listSchedules()

	return (
		<>
			<PageHeader
				title={t("title")}
				back={{ href: "/payments", label: t("back") }}
				aside={
					<ButtonLink href="/payments/new">
						+ {t("new")}
					</ButtonLink>
				}
			/>
			<PageBody>
				<Panel srTitle={t("title")}>
					{schedules.length === 0 ? (
						<EmptyState
							action={
								<ButtonLink href="/payments/new">
									+ {t("new")}
								</ButtonLink>
							}
						>
							{t("empty")}
						</EmptyState>
					) : (
						<ul>
							{schedules.map((schedule) => (
								<li
									key={schedule.id}
									className="relative -mx-1.5 grid grid-cols-[34px_minmax(0,1fr)_auto_14px] items-center gap-3 rounded-row border-t-1.5 border-paper-300 px-1.5 py-2.5 first:border-t-0 hover:bg-paper-100"
								>
									<RowIcon tone="honey">↻</RowIcon>
									<div className="min-w-0">
										<Link
											href={`/payments/recurring/${schedule.id}`}
											className="block truncate text-lead font-bold no-underline after:absolute after:inset-0"
										>
											{schedule.payerName ??
												schedule.description ??
												t("untitled")}
										</Link>
										<div className="truncate text-meta text-ink-600">
											{[
												t(
													`every.${schedule.frequency}`,
												),
												schedule.payerName &&
												schedule.description
													? schedule.description
													: null,
												schedule.nextDueDate
													? t("next", {
															date: formatMoment(
																format,
																schedule.nextDueDate,
																"medium",
															),
														})
													: null,
											]
												.filter(Boolean)
												.join(" · ")}
										</div>
									</div>
									<div className="flex flex-col items-end">
										<span className="text-lead font-bold tabular-nums">
											{formatMoney(
												format,
												schedule.amount,
												schedule.currency,
											)}
										</span>
										<ScheduleStatusBadge
											status={schedule.status}
										/>
									</div>
									<span
										aria-hidden="true"
										className="font-bold text-paper-600"
									>
										›
									</span>
								</li>
							))}
						</ul>
					)}
				</Panel>
			</PageBody>
		</>
	)
}
