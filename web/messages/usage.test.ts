import { readFileSync, readdirSync } from "node:fs"
import { join, relative } from "node:path"

import { parse } from "@formatjs/icu-messageformat-parser"
import { describe, expect, it } from "vitest"

import englishMessages from "@/messages/en.json"
import italianMessages from "@/messages/it.json"

/**
 * Every literal `t("…")` in the app, checked against the catalogue.
 *
 * Two ways a translation silently fails, both seen in this codebase: the key
 * does not exist under the namespace the component scoped itself to, and the
 * message declares an ICU argument the call site never supplies. next-intl
 * treats both the same way — it renders the key path — so the page keeps
 * working and quietly shows `banks.templates.hint` to the user.
 *
 * Only literal keys are checked. A key held in a variable (an action's error)
 * is out of reach here and is covered by action-errors.test.ts instead.
 */
const ROOT = join(import.meta.dirname, "..")

const SOURCE_DIRECTORIES = ["app", "components"]

/** `const t = useTranslations("payments")` — and the unscoped form. */
const SCOPE =
	/(?:const|let)\s+(\w+)\s*=\s*(?:await\s+)?(?:useTranslations|getTranslations)\(\s*(?:"([^"]*)")?\s*\)/g

function sourceFiles(directory: string): string[] {
	return readdirSync(directory, { withFileTypes: true }).flatMap(
		(entry) => {
			const path = join(directory, entry.name)
			if (entry.isDirectory()) {
				return sourceFiles(path)
			}
			return /\.tsx?$/.test(entry.name) &&
				!entry.name.endsWith(".test.ts")
				? [path]
				: []
		},
	)
}

type Usage = {
	file: string
	key: string
	suppliesValues: boolean
}

/**
 * A call may pass values on the same line or on the next one, so the argument
 * check reads a small window rather than a single line.
 *
 * Scopes are resolved by position, not per file: one module routinely declares
 * `t` twice in two components, and taking the last declaration would attribute
 * every call in the file to the wrong namespace.
 */
function usages(file: string, source: string): Usage[] {
	const declarations = [...source.matchAll(SCOPE)].map((match) => ({
		at: match.index,
		name: match[1]!,
		namespace: match[2] ?? "",
	}))

	if (declarations.length === 0) {
		return []
	}

	const names = new Set(declarations.map((scope) => scope.name))
	const found: Usage[] = []

	for (const name of names) {
		const call = new RegExp(
			`\\b${name}(?:\\.rich)?\\(\\s*"([^"]+)"([\\s\\S]{0,40})`,
			"g",
		)

		for (const match of source.matchAll(call)) {
			const scope = declarations
				.filter(
					(candidate) =>
						candidate.name === name &&
						candidate.at <= match.index,
				)
				.at(-1)

			if (!scope) {
				continue
			}

			found.push({
				file,
				key: scope.namespace
					? `${scope.namespace}.${match[1]}`
					: match[1]!,
				suppliesValues: /^\s*,\s*\{/.test(match[2]!),
			})
		}
	}

	return found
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

/** The names an ICU message expects at format time. */
function icuArguments(message: string): string[] {
	return parse(message)
		.filter((node) => "value" in node && node.type !== 0)
		.map((node) => String((node as { value: unknown }).value))
}

const found = SOURCE_DIRECTORIES.flatMap((directory) =>
	sourceFiles(join(ROOT, directory)).flatMap((file) =>
		usages(relative(ROOT, file), readFileSync(file, "utf8")),
	),
)

describe("translation usage", () => {
	it("finds the call sites at all", () => {
		expect(found.length).toBeGreaterThan(100)
	})

	it("resolves every key in both languages", () => {
		for (const [locale, messages] of [
			["it", italianMessages],
			["en", englishMessages],
		] as const) {
			for (const usage of found) {
				expect(
					resolve(messages, usage.key),
					`${locale}: ${usage.key} (${usage.file})`,
				).toBeTypeOf("string")
			}
		}
	})

	/**
	 * A message quoting `{{amount}}` as documentation rather than asking for a
	 * value must escape the braces, or ICU reads them as an argument nobody
	 * passes and the whole message is replaced by its key.
	 */
	it("supplies every argument the message declares", () => {
		for (const usage of found) {
			const message = resolve(italianMessages, usage.key)
			if (typeof message !== "string") {
				continue
			}

			const required = icuArguments(message)
			if (required.length > 0 && !usage.suppliesValues) {
				expect.fail(
					`${usage.key} (${usage.file}) needs ${required.join(", ")} but is called with no values`,
				)
			}
		}
	})
})
