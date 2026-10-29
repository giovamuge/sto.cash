/**
 * How long ago, in the shortest form that still reads: `12m`, `3h`, `4d`.
 *
 * The ledger shows this on every row, where a formatted date would cost a
 * column and still need arithmetic from the reader — "is this one older than
 * the fallback window?" is the actual question being asked.
 *
 * A plain function rather than a component: it reads the clock, which is not
 * something a render is allowed to do.
 */
export function formatAge(
	from: string | Date,
	now: number = Date.now(),
): string {
	const started =
		typeof from === "string"
			? new Date(from).getTime()
			: from.getTime()

	if (Number.isNaN(started)) {
		return "—"
	}

	const minutes = Math.max(0, Math.round((now - started) / 60_000))

	if (minutes < 60) {
		return `${minutes}m`
	}

	if (minutes < 1440) {
		return `${Math.round(minutes / 60)}h`
	}

	return `${Math.round(minutes / 1440)}d`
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
