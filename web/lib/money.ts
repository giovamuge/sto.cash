/**
 * Reads an amount the way the person in front of the keyboard writes it — the
 * same rule as the app's AmountParser, tested with the same cases.
 *
 * An Italian types `42,50`. A `<input type="number">` refuses it outright on an
 * Italian keyboard layout, and `Number("42,50")` is NaN — so the field either
 * rejects a correct amount or silently loses the decimals. Both are worse than
 * parsing the two separators ourselves.
 *
 * The ambiguous case is a string carrying both, where the *last* separator is
 * the decimal one and the other is a thousands group: `1.234,56` and `1,234.56`
 * are the same number written in two conventions, and which is which is
 * decided by order, not by locale guessing.
 */
export function parseAmount(input: string): number | null {
	const text = input.replace(/\s/g, "")
	if (
		text.length === 0 ||
		text.length > MAX_LENGTH ||
		!/^[\d.,]+$/.test(text)
	) {
		return null
	}

	const lastComma = text.lastIndexOf(",")
	const lastDot = text.lastIndexOf(".")
	const at = Math.max(lastComma, lastDot)

	let integer = text
	let fraction = ""
	if (at >= 0) {
		const decimal = text.charAt(at)
		const group = decimal === "," ? "." : ","
		integer = text.slice(0, at)
		fraction = text.slice(at + 1)
		// A second decimal separator ("1.234.567", "4,,5") is no amount.
		if (integer.includes(decimal)) {
			return null
		}
		integer = integer.split(group).join("")
	}

	// Cents at most, never rounded: "1,999" or "1.234" could be a thousand
	// or a typo, and guessing either way asks for the wrong amount.
	if (
		!/^\d+$/.test(integer) ||
		(at >= 0 && !/^\d{1,2}$/.test(fraction))
	) {
		return null
	}

	const value = Number(`${integer}.${fraction || "0"}`)
	return Number.isFinite(value) && value > 0 ? value : null
}

/** Longer than any amount anyone types; a cap before any work. */
/** The currencies a request can be made in — the list the form offers. */
export const CURRENCIES = ["EUR", "USD", "GBP", "CHF"] as const

export type CurrencyCode = (typeof CURRENCIES)[number]

const MAX_LENGTH = 24
