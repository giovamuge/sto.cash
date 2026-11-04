export type Age = {
	unit: "minutes" | "hours" | "days"
	count: number
}

/**
 * How long ago, in the one unit that reads shortest: minutes below an hour,
 * hours below a day, days after. Null for a date that cannot be read.
 *
 * The ledger shows this on every row, where a formatted date would cost a
 * column and still need arithmetic from the reader — "is this one older than
 * the fallback window?" is the actual question being asked. The words for the
 * units are the language's (`age.*` in the catalogue); this only says which.
 *
 * A plain function rather than a component: it reads the clock, which is not
 * something a render is allowed to do.
 */
export function ageOf(
	from: string | Date,
	now: number = Date.now(),
): Age | null {
	const started =
		typeof from === "string"
			? new Date(from).getTime()
			: from.getTime()

	if (Number.isNaN(started)) {
		return null
	}

	const minutes = Math.max(0, Math.round((now - started) / 60_000))

	if (minutes < 60) {
		return { unit: "minutes", count: minutes }
	}

	if (minutes < 1440) {
		return { unit: "hours", count: Math.round(minutes / 60) }
	}

	return { unit: "days", count: Math.round(minutes / 1440) }
}

/** What reads in place of an age that cannot be worked out. */
export const NO_AGE = "—"

/**
 * An age as text, in the reader's language: `12m`, `3h`, `4d` in English.
 * `t` is the `age` namespace's translator.
 */
export function formatAge(
	t: (unit: Age["unit"], values: { count: number }) => string,
	from: string | Date,
	now?: number,
): string {
	const age = ageOf(from, now)
	return age ? t(age.unit, { count: age.count }) : NO_AGE
}

/**
 * Whether more than `ms` has passed since `since` (epoch milliseconds). Here
 * for the same reason as `formatAge`: it reads the clock.
 */
export function hasElapsed(
	since: number,
	ms: number,
	now: number = Date.now(),
): boolean {
	return now - since > ms
}
