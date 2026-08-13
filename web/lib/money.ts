/**
 * Reads an amount the way the person in front of the keyboard writes it.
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
	const text = input.trim().replace(/\s/g, "")

	if (text.length === 0) {
		return null
	}

	if (!/^\d{1,3}(?:[.,]?\d+)*$/.test(text) && !/^\d+$/.test(text)) {
		return null
	}

	const lastComma = text.lastIndexOf(",")
	const lastDot = text.lastIndexOf(".")

	let normalized: string

	if (lastComma >= 0 && lastDot >= 0) {
		// Both present: the later one separates the decimals.
		const decimalSeparator = lastComma > lastDot ? "," : "."
		const groupSeparator = decimalSeparator === "," ? "." : ","

		normalized = text
			.split(groupSeparator)
			.join("")
			.replace(decimalSeparator, ".")
	} else if (lastComma >= 0) {
		normalized = text.replace(",", ".")
	} else {
		normalized = text
	}

	const value = Number(normalized)

	return Number.isFinite(value) && value > 0 ? value : null
}
