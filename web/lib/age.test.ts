import { describe, expect, it } from "vitest"

import { ageOf, formatAge } from "@/lib/age"

const NOW = new Date("2026-08-13T12:00:00Z").getTime()

const ago = (minutes: number) =>
	new Date(NOW - minutes * 60_000).toISOString()

describe("ageOf", () => {
	it("counts minutes below an hour", () => {
		expect(ageOf(ago(0), NOW)).toEqual({
			unit: "minutes",
			count: 0,
		})
		expect(ageOf(ago(12), NOW)).toEqual({
			unit: "minutes",
			count: 12,
		})
		expect(ageOf(ago(59), NOW)).toEqual({
			unit: "minutes",
			count: 59,
		})
	})

	it("switches to hours at an hour", () => {
		expect(ageOf(ago(60), NOW)).toEqual({
			unit: "hours",
			count: 1,
		})
		expect(ageOf(ago(150), NOW)).toEqual({
			unit: "hours",
			count: 3,
		})
	})

	it("switches to days at a day", () => {
		expect(ageOf(ago(1440), NOW)).toEqual({
			unit: "days",
			count: 1,
		})
		expect(ageOf(ago(4300), NOW)).toEqual({
			unit: "days",
			count: 3,
		})
	})

	/** Clock skew between the API and the browser must not print "-3m". */
	it("never reports a negative age", () => {
		expect(ageOf(ago(-90), NOW)).toEqual({
			unit: "minutes",
			count: 0,
		})
	})

	it("degrades to a dash on an unparseable date", () => {
		expect(ageOf("not a date", NOW)).toBeNull()
	})
})

describe("formatAge", () => {
	const t = (unit: string, { count }: { count: number }) =>
		`${count}${unit[0]}`

	it("says the unit in the translator's words", () => {
		expect(formatAge(t, ago(12), NOW)).toBe("12m")
		expect(formatAge(t, ago(150), NOW)).toBe("3h")
	})

	it("degrades to a dash on an unparseable date", () => {
		expect(formatAge(t, "not a date", NOW)).toBe("—")
	})
})
