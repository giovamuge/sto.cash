import { beforeEach, describe, expect, it, vi } from "vitest"

const revalidatePath = vi.fn()
vi.mock("next/cache", () => ({ revalidatePath }))

const { revalidateViews, viewsFor } = await import("@/lib/revalidate")

const CONSOLE = { path: "/", type: "layout" }

describe("viewsFor", () => {
	it("always starts with the console layout, which holds the counters and Home", () => {
		expect(viewsFor([])).toEqual([CONSOLE])
		expect(viewsFor(["settings"])[0]).toEqual(CONSOLE)
	})

	it("maps a payment change to the payments and the review queue", () => {
		expect(viewsFor(["payments"])).toEqual([
			CONSOLE,
			{ path: "/payments", type: "layout" },
			{ path: "/payments/review" },
		])
	})

	it("lets an account change reach the wizard, the link and settings", () => {
		const paths = viewsFor(["accounts"]).map((v) => v.path)
		expect(paths).toEqual(
			expect.arrayContaining([
				"/payout-methods",
				"/payments",
				"/link",
				"/settings",
			]),
		)
	})

	it("lets a mailbox change reach the inbox and the accounts watching it", () => {
		const paths = viewsFor(["mailboxes"]).map((v) => v.path)
		expect(paths).toEqual(["/", "/inbox", "/payout-methods"])
	})

	it("lists a view once when two areas share it", () => {
		const views = viewsFor(["accounts", "mailboxes", "settings"])
		const keys = views.map((v) => `${v.path}|${v.type ?? ""}`)
		expect(new Set(keys).size).toBe(keys.length)
	})
})

describe("revalidateViews", () => {
	beforeEach(() => revalidatePath.mockClear())

	it("revalidates the console even for a change to nothing in particular", () => {
		revalidateViews()
		expect(revalidatePath).toHaveBeenCalledWith("/", "layout")
	})

	it("revalidates every view of the area", () => {
		revalidateViews("profile")
		expect(revalidatePath).toHaveBeenCalledWith("/", "layout")
		expect(revalidatePath).toHaveBeenCalledWith(
			"/link",
			undefined,
		)
	})
})
