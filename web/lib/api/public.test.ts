import { afterEach, describe, expect, it, vi } from "vitest"

import { getPublicCode } from "@/lib/api/public-code"
import { getPublicPayment } from "@/lib/api/public"
import { getPublicProfile } from "@/lib/api/public-profile"

vi.mock("next/headers", () => ({
	headers: async () => new Headers(),
	cookies: async () => ({ get: () => undefined }),
}))

afterEach(() => vi.unstubAllGlobals())

describe.each([
	["a payment", () => getPublicPayment("PAYX7K29Q4M")],
	["a code", () => getPublicCode("giulia", "CORSO25")],
	["a profile", () => getPublicProfile("giulia", undefined)],
])("%s opened by its public link", (_, read) => {
	it.each([
		[404, "notFound"],
		[429, "unavailable"],
		[500, "unavailable"],
	])("answered %i is %s", async (status, kind) => {
		vi.stubGlobal(
			"fetch",
			async () => new Response(null, { status }),
		)

		expect((await read()).kind).toBe(kind)
	})
})
