import type { getFormatter } from "next-intl/server"

/**
 * How the console writes an amount and a moment. next-intl's formatter knows
 * the locale; these fix the shape, so the same amount reads the same on every
 * page — and a currency or a style is changed in one place.
 */
type Formatter = Awaited<ReturnType<typeof getFormatter>>

export function formatMoney(
	format: Formatter,
	amount: number,
	currency: string,
): string {
	return format.number(amount, { style: "currency", currency })
}

/**
 * An amount with its two decimals and nothing else — no currency, no
 * grouping — as a person types or pastes it into an amount field. In the
 * reader's own decimal separator: `45,00` where a comma is the convention.
 */
export function formatPlainAmount(
	format: Formatter,
	amount: number,
): string {
	return format.number(amount, {
		minimumFractionDigits: 2,
		maximumFractionDigits: 2,
		useGrouping: false,
	})
}

/**
 * - `long`: a day, spelled out — a due date;
 * - `medium`: a day, compact — a creation date in a list;
 * - `moment`: a day and the time — something that happened;
 * - `brief`: the same, as short as it goes — a row of a mail list.
 */
export type MomentStyle = "long" | "medium" | "moment" | "brief"

export const STYLES = {
	long: { dateStyle: "long" },
	medium: { dateStyle: "medium" },
	moment: { dateStyle: "medium", timeStyle: "short" },
	brief: { dateStyle: "short", timeStyle: "short" },
} as const satisfies Record<MomentStyle, object>

export function formatMoment(
	format: Formatter,
	value: string | Date,
	style: MomentStyle = "moment",
): string {
	return format.dateTime(
		typeof value === "string" ? new Date(value) : value,
		STYLES[style],
	)
}
