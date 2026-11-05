import { readFileSync, readdirSync } from "node:fs"
import { join } from "node:path"

import { describe, expect, it } from "vitest"

import englishMessages from "@/messages/en.json"
import italianMessages from "@/messages/it.json"

/**
 * A Server Action reports failure as a message key, and `FormError` resolves
 * it from the root of the catalogue. Nothing in the type system says the key
 * has to exist there: `{ error: "amountPositive" }` compiles, and next-intl
 * renders the unresolved path verbatim, so the first sign of the mistake is a
 * user reading `payments.common.genericError` on the page.
 *
 * This test is what turns that into a red run. It reads the actions rather
 * than a hand-maintained list, so a key added tomorrow is covered today.
 */
const ACTION_DIRECTORY = join(import.meta.dirname, "..", "app")

/** Only literals that could plausibly be a key, and only where an error is returned. */
const KEY = /^[a-z][A-Za-z0-9]*(?:\.[A-Za-z0-9]+)*$/

function actionFiles(directory: string): string[] {
	return readdirSync(directory, { withFileTypes: true }).flatMap(
		(entry) => {
			const path = join(directory, entry.name)
			if (entry.isDirectory()) {
				return actionFiles(path)
			}
			// The public profile's codes ("wrong", "invalid") are local to
			// profilePage.errors, not catalogue paths; action-validation.test.ts
			// checks them.
			return entry.name.endsWith("actions.ts") &&
				!path.includes("[slug]")
				? [path]
				: []
		},
	)
}

/**
 * A key sits either on the `error:` line itself or on one of the branches of a
 * ternary just below it, so the two following lines are read as continuations.
 */
function errorKeys(source: string): string[] {
	const lines = source.split("\n")
	const keys: string[] = []

	lines.forEach((line, index) => {
		if (!line.includes("error:")) {
			return
		}

		for (const candidate of lines.slice(index, index + 3)) {
			const isContinuation =
				candidate === line || /^\s*[?:]/.test(candidate)

			if (!isContinuation) {
				break
			}

			for (const match of candidate.matchAll(/"([^"]*)"/g)) {
				const literal = match[1] ?? ""
				if (KEY.test(literal)) {
					keys.push(literal)
				}
			}
		}
	})

	return keys
}

function resolve(
	messages: Record<string, unknown>,
	key: string,
): unknown {
	return key
		.split(".")
		.reduce<unknown>(
			(node, part) =>
				node && typeof node === "object"
					? (node as Record<string, unknown>)[part]
					: undefined,
			messages,
		)
}

const keys = [
	...new Set(
		actionFiles(ACTION_DIRECTORY).flatMap((file) =>
			errorKeys(readFileSync(file, "utf8")),
		),
	),
].sort()

describe("server action error keys", () => {
	/** A regex that quietly stops matching would make every assertion vacuous. */
	it("are actually found in the action files", () => {
		expect(keys.length).toBeGreaterThanOrEqual(5)
		expect(keys).toContain("common.genericError")
	})

	it("resolve to a string in both languages", () => {
		for (const [locale, messages] of [
			["it", italianMessages],
			["en", englishMessages],
		] as const) {
			for (const key of keys) {
				expect(
					resolve(messages, key),
					`${locale}: ${key}`,
				).toBeTypeOf("string")
			}
		}
	})
})
