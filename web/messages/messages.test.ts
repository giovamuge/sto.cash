import { describe, expect, it } from "vitest"

// Aliased: `it` is also vitest's test function.
import englishMessages from "@/messages/en.json"
import italianMessages from "@/messages/it.json"

/**
 * A missing key does not fail the build — next-intl renders the key itself, so
 * the first sign is a user seeing `banks.templates.hint` on a page. This test
 * is what turns that into a red run instead.
 */
function flatten(
	value: unknown,
	prefix = "",
): Record<string, string> {
	if (typeof value === "string") {
		return { [prefix]: value }
	}

	if (value === null || typeof value !== "object") {
		return {}
	}

	return Object.entries(value as Record<string, unknown>).reduce(
		(acc, [key, nested]) => ({
			...acc,
			...flatten(nested, prefix ? `${prefix}.${key}` : key),
		}),
		{},
	)
}

const italian = flatten(italianMessages)
const english = flatten(englishMessages)

describe("translations", () => {
	it("define the same keys in both languages", () => {
		expect(Object.keys(english).sort()).toEqual(
			Object.keys(italian).sort(),
		)
	})

	it("leave no value empty", () => {
		for (const [locale, messages] of [
			["it", italian],
			["en", english],
		] as const) {
			for (const [key, value] of Object.entries(messages)) {
				expect(value.trim(), `${locale}.${key}`).not.toBe("")
			}
		}
	})

	/**
	 * An interpolation present in one language and absent in the other renders
	 * a literal `{count}` to half the users.
	 */
	it("use the same placeholders in both languages", () => {
		const placeholders = (text: string) =>
			(text.match(/\{[a-zA-Z]+\}/g) ?? []).sort()

		for (const key of Object.keys(italian)) {
			expect(placeholders(english[key]!), key).toEqual(
				placeholders(italian[key]!),
			)
		}
	})
})
