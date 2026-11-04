import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { formatMoment, formatMoney } from "@/lib/format"
import { EmptyState, SectionRow } from "@/components/ui/section-parts"
import { ScheduleStatusBadge } from "@/app/(app)/payments/recurring/schedule-status"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listSchedules } from "@/lib/api/schedules"

/** Every recurring request, with what it asks for and when it next falls due. */
export default async function RecurringPage() {
	const t = await getTranslations("recurring")
	const format = await getFormatter()
	const schedules = await listSchedules()

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={
					<ButtonLink href="/payments/new" size="lg">
						+ {t("new")}
					</ButtonLink>
				}
			/>
			<PageBody>
				<div>
					<ButtonLink
						href="/payments"
						variant="outline"
						size="sm"
					>
						← {t("back")}
					</ButtonLink>
				</div>
				<Section title={t("title").toUpperCase()}>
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
								<SectionRow
									as="li"
									key={schedule.id}
									className="relative flex items-center gap-3 hover:bg-paper-100"
								>
									<div className="min-w-0 flex-1">
										<Link
											href={`/payments/recurring/${schedule.id}`}
											className="block truncate text-sm font-bold no-underline after:absolute after:inset-0"
										>
											{schedule.description ??
												schedule.payerName ??
												t("untitled")}
										</Link>
										<div className="truncate text-xs text-ink-600">
											{[
												t(
													`every.${schedule.frequency}`,
												),
												schedule.payerName &&
												schedule.description
													? schedule.payerName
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
									<div className="flex flex-col items-end gap-1">
										<span className="font-mono text-sm font-bold tabular-nums">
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
								</SectionRow>
							))}
						</ul>
					)}
				</Section>
			</PageBody>
		</>
	)
}
