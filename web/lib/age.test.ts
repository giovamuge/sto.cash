import { describe, expect, it } from "vitest"

import { formatAge } from "@/lib/age"

const NOW = new Date("2026-08-13T12:00:00Z").getTime()

const ago = (minutes: number) =>
	new Date(NOW - minutes * 60_000).toISOString()

describe("formatAge", () => {
	it("reports minutes below an hour", () => {
		expect(formatAge(ago(0), NOW)).toBe("0m")
		expect(formatAge(ago(12), NOW)).toBe("12m")
		expect(formatAge(ago(59), NOW)).toBe("59m")
	})

	it("switches to hours at an hour", () => {
		expect(formatAge(ago(60), NOW)).toBe("1h")
		expect(formatAge(ago(150), NOW)).toBe("3h")
	})

	it("switches to days at a day", () => {
		expect(formatAge(ago(1440), NOW)).toBe("1d")
		expect(formatAge(ago(4300), NOW)).toBe("3d")
	})

	/** Clock skew between the API and the browser must not print "-3m". */
	it("never reports a negative age", () => {
		expect(formatAge(ago(-90), NOW)).toBe("0m")
	})

	it("degrades to a dash on an unparseable date", () => {
		expect(formatAge("not a date", NOW)).toBe("—")
	})
})
