"use client"

import { useTranslations } from "next-intl"

import { Field, Input } from "@/components/ui/field"
import { cn } from "@/lib/cn"

export const REPEATS = [
	"once",
	"Weekly",
	"Monthly",
	"Yearly",
] as const
export type Repeat = (typeof REPEATS)[number]

/** Today in the browser's own calendar, as the date input expects it. */
export function localToday(): string {
	const now = new Date()
	const offset = now.getTimezoneOffset() * 60_000
	return new Date(now.getTime() - offset).toISOString().slice(0, 10)
}

/**
 * When: once or again and again, and by which date. For a one-off request the
 * date is optional — "entro il" — and is what reminders are timed from; for a
 * repeating one it is the first due date, and every later one follows from it.
 * Controlled by the wizard, which must validate it before leaving the step:
 * a required field in a hidden step blocks submission without saying why.
 */
export function WhenFields({
	repeat,
	onRepeatChange,
	dueDate,
	onDueDateChange,
}: {
	repeat: Repeat
	onRepeatChange: (repeat: Repeat) => void
	dueDate: string
	onDueDateChange: (date: string) => void
}) {
	const t = useTranslations("request")
	const common = useTranslations("common")
	const recurring = repeat !== "once"

	return (
		<>
			<fieldset className="flex flex-col gap-1.5">
				<legend className="micro-label mb-1.5">
					{t("repeat.label")}
				</legend>
				<div className="flex flex-wrap gap-2">
					{REPEATS.map((option) => (
						<label
							key={option}
							className={cn(
								"press cursor-pointer rounded-full border-2 border-ink px-3 py-1.5 text-xs font-bold",
								repeat === option
									? "bg-ink text-paper-100"
									: "bg-paper-50",
							)}
						>
							<input
								type="radio"
								name="repeat"
								value={option}
								checked={repeat === option}
								onChange={() =>
									onRepeatChange(option)
								}
								className="sr-only"
							/>
							{t(`repeat.${option}`)}
						</label>
					))}
				</div>
			</fieldset>

			<div className="grid gap-4 sm:grid-cols-2">
				<Field
					label={recurring ? t("firstDate") : t("dueDate")}
					hint={
						recurring
							? t("firstDateHint")
							: t("dueDateHint")
					}
					htmlFor="dueDate"
					optional={
						recurring ? undefined : common("optional")
					}
				>
					<Input
						id="dueDate"
						name="dueDate"
						type="date"
						min={localToday()}
						value={dueDate}
						onChange={(event) =>
							onDueDateChange(event.target.value)
						}
					/>
				</Field>

				{recurring ? (
					<Field
						label={t("occurrences")}
						hint={t("occurrencesHint")}
						htmlFor="occurrences"
						optional={common("optional")}
					>
						<Input
							id="occurrences"
							name="occurrences"
							type="number"
							inputMode="numeric"
							min={1}
							max={520}
							placeholder="12"
						/>
					</Field>
				) : null}
			</div>
		</>
	)
}
