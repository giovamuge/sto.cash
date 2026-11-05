import { describe, expect, it } from "vitest"

import {
	checkPhrases,
	readPhrases,
} from "@/lib/mailboxes/probe-keywords"

describe("readPhrases", () => {
	it("reads one phrase per line and drops the blank ones", () => {
		expect(
			readPhrases(" bonifico \r\n\r\naccredito\n   \n"),
		).toEqual(["bonifico", "accredito"])
	})

	it("reads nothing from nothing", () => {
		expect(readPhrases(null)).toEqual([])
		expect(readPhrases("")).toEqual([])
	})
})

describe("checkPhrases", () => {
	const phrases = (count: number, length = 5) =>
		Array.from({ length: count }, (_, index) =>
			`${index}`.padEnd(length, "x"),
		)

	it("asks for a phrase in a filter by words", () => {
		expect(checkPhrases([], { required: true })).toBe("required")
		expect(checkPhrases([], { required: false })).toBeNull()
	})

	it("allows five phrases of sixty characters", () => {
		expect(
			checkPhrases(phrases(5, 60), { required: true }),
		).toBeNull()
	})

	it("refuses a sixth phrase and a sixty-first character", () => {
		expect(checkPhrases(phrases(6), { required: true })).toBe(
			"tooLong",
		)
		expect(checkPhrases(phrases(1, 61), { required: true })).toBe(
			"tooLong",
		)
	})
})
