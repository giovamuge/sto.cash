import { readdirSync, readFileSync } from "node:fs"
import { join } from "node:path"

import { describe, expect, it } from "vitest"

import { APP_SEGMENTS, isProfilePath } from "@/lib/app-routes"

const APP = join(import.meta.dirname, "..", "app")

/** Folders that become a URL segment, looking through (route groups). */
function routeSegments(directory: string): string[] {
	return readdirSync(directory, { withFileTypes: true })
		.filter((entry) => entry.isDirectory())
		.flatMap((entry) => {
			if (entry.name.startsWith("(")) {
				return routeSegments(join(directory, entry.name))
			}
			return entry.name.startsWith("[") ? [] : [entry.name]
		})
}

describe("APP_SEGMENTS", () => {
	it("lists every top-level page the app serves", () => {
		for (const segment of routeSegments(APP)) {
			expect(
				APP_SEGMENTS,
				`app/${segment} is not in APP_SEGMENTS`,
			).toContain(segment)
		}
	})

	/**
	 * Cross-checked against the API's own reserved list, so a slug can never be
	 * created that the console would shadow.
	 */
	it("is reserved by the API as well", () => {
		const domain = readFileSync(
			join(
				import.meta.dirname,
				"..",
				"..",
				"src",
				"StoCash.Domain",
				"Profiles",
				"ProfileSlug.cs",
			),
			"utf8",
		)
		const reserved = new Set(
			[...domain.matchAll(/^\s*"([a-z-]+)",$/gm)].map(
				(match) => match[1],
			),
		)

		for (const segment of APP_SEGMENTS) {
			expect(
				reserved,
				`"${segment}" is not reserved in ProfileSlug.cs`,
			).toContain(segment)
		}
	})
})

describe("isProfilePath", () => {
	it.each([
		"/mario",
		"/mario-rossi",
		"/Mario",
		"/mario/avatar",
		"/mario/CORSO25",
	])("treats %s as a profile", (path) => {
		expect(isProfilePath(path)).toBe(true)
	})

	it.each([
		"/",
		"/payments",
		"/pay",
		"/settings",
		"/mario/x",
		"/link/avatar",
		"/link/codes",
		"/payments/new",
		"/mario/corso-25",
		"/payments/avatar",
		"/ab",
		"/-mario",
		"/favicon.ico",
	])("leaves %s to the console", (path) => {
		expect(isProfilePath(path)).toBe(false)
	})
})
