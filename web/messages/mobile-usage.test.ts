import { readFileSync, readdirSync } from "node:fs"
import { join } from "node:path"

import { describe, expect, it } from "vitest"

import englishMessages from "@/messages/en.json"
import italianMessages from "@/messages/it.json"

/**
 * The phone app shows this same catalogue, compiled in. A text no page of the
 * console uses any more may still be the app's: removing it here leaves the
 * bare key, `home.addCard`, on the phone's screen.
 */
const APP = join(import.meta.dirname, "../../src/StoCash.Mobile")

/** The app's own table, for what the console does not say. */
const OWN_TEXTS = join(APP, "Ui/Localization")

/** A dotted literal in one of the catalogue's namespaces. */
const KEY = new RegExp(
	`"((?:${Object.keys(italianMessages).join("|")})(?:\\.[A-Za-z_]+)+)"`,
	"g",
)

/** The fixed part of a key completed at run time: `$"home.connection.{state}"`. */
const GROUP = /\$"([a-z][A-Za-z]+(?:\.[A-Za-z]+)+)\.\{/g

function sourceFiles(directory: string): string[] {
	return readdirSync(directory, { withFileTypes: true }).flatMap(
		(entry) => {
			const path = join(directory, entry.name)
			if (entry.isDirectory()) {
				return ["bin", "obj"].includes(entry.name) ||
					path === OWN_TEXTS
					? []
					: sourceFiles(path)
			}
			return entry.name.endsWith(".cs") ? [path] : []
		},
	)
}

const sources = sourceFiles(APP).map((file) =>
	readFileSync(file, "utf8"),
)

const found = (pattern: RegExp) =>
	[
		...new Set(
			sources.flatMap((source) =>
				[...source.matchAll(pattern)].map(
					(match) => match[1]!,
				),
			),
		),
	].sort()

const keys = found(KEY)
const groups = found(GROUP)

const resolve = (messages: object, key: string) =>
	key
		.split(".")
		.reduce<unknown>(
			(node, part) =>
				(node as Record<string, unknown> | undefined)?.[part],
			messages,
		)

describe("the phone app's texts", () => {
	it("finds the app's keys", () => {
		expect(keys.length).toBeGreaterThan(100)
		expect(groups.length).toBeGreaterThan(10)
	})

	it.each([
		["it", italianMessages],
		["en", englishMessages],
	])("exist in %s", (_, messages) => {
		expect(
			keys.filter(
				(key) => typeof resolve(messages, key) !== "string",
			),
		).toEqual([])
		expect(
			groups.filter(
				(group) =>
					typeof resolve(messages, group) !== "object",
			),
		).toEqual([])
	})
})
