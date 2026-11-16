"use client"

import { useSyncExternalStore, type Ref } from "react"
import { useTranslations } from "next-intl"

import { SegmentedRadios } from "@/app/(app)/payments/new/segmented-radios"
import { Field, Input } from "@/components/ui/field"

export const REPEATS = [
	"once",
	"Weekly",
	"Monthly",
	"Yearly",
] as const
export type Repeat = (typeof REPEATS)[number]

/** Today in the browser's own calendar, as the date input expects it. */
function localToday(): string {
	const now = new Date()
	const offset = now.getTimezoneOffset() * 60_000
	return new Date(now.getTime() - offset).toISOString().slice(0, 10)
}

const noSubscription = () => () => {}

/**
 * Today for the date input's `min`. The server has no calendar of the visitor's
 * own — its day is the server's, which near midnight is yesterday or tomorrow
 * to them — so it renders no minimum and the browser fills in its own once
 * hydrated, instead of the markup disagreeing with what hydrates it.
 */
function useToday(): string | undefined {
	return useSyncExternalStore(
		noSubscription,
		localToday,
		() => undefined,
	)
}

/** Once, or again and again. */
export function RepeatField({
	repeat,
	onRepeatChange,
}: {
	repeat: Repeat
	onRepeatChange: (repeat: Repeat) => void
}) {
	const t = useTranslations("request")

	return (
		<SegmentedRadios
			name="repeat"
			legend={t("repeat.label")}
			options={REPEATS.map((value) => ({
				value,
				label: t(`repeat.${value}`),
			}))}
			value={repeat}
			onChange={onRepeatChange}
		/>
	)
}

/**
 * The date. For a one-off request it is optional — "entro il" — and is what
 * reminders are timed from; for a repeating one it is the first due date, and
 * every later one follows from it. Controlled by the form, which must validate
 * it before submitting: a required field that is hidden blocks submission
 * without saying why.
 */
export function DueDateField({
	recurring,
	dueDate,
	onDueDateChange,
	error,
	inputRef,
}: {
	recurring: boolean
	dueDate: string
	onDueDateChange: (date: string) => void
	error?: string
	inputRef?: Ref<HTMLInputElement>
}) {
	const t = useTranslations("request")
	const common = useTranslations("common")
	const today = useToday()

	return (
		<Field
			label={recurring ? t("firstDate") : t("dueDate")}
			hint={recurring ? t("firstDateHint") : t("dueDateHint")}
			htmlFor="dueDate"
			error={error}
			optional={recurring ? undefined : common("optional")}
		>
			<Input
				ref={inputRef}
				id="dueDate"
				name="dueDate"
				type="date"
				min={today}
				value={dueDate}
				onChange={(event) =>
					onDueDateChange(event.target.value)
				}
			/>
		</Field>
	)
}

/** How many times a repeating request is issued; empty means until stopped. */
export function OccurrencesField() {
	const t = useTranslations("request")
	const common = useTranslations("common")

	return (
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
	)
}
