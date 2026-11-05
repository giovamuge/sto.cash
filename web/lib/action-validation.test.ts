import { beforeEach, describe, expect, it, vi } from "vitest"

import englishMessages from "@/messages/en.json"
import italianMessages from "@/messages/it.json"

const mocks = vi.hoisted(() => ({
	updateProfile: vi.fn(),
	unlockProfile: vi.fn(),
	createPayment: vi.fn(),
	createSchedule: vi.fn(),
	saveProfile: vi.fn(),
}))

vi.mock("next/cache", () => ({ revalidatePath: vi.fn() }))
vi.mock("next/headers", () => ({
	cookies: async () => ({ set: vi.fn() }),
}))
vi.mock("next/navigation", () => ({
	redirect: (url: string) => {
		throw new Error(`redirect:${url}`)
	},
	notFound: () => {
		throw new Error("notFound")
	},
}))
vi.mock("@/lib/api/auth", () => ({
	updateProfile: mocks.updateProfile,
}))
vi.mock("@/lib/api/public-profile", () => ({
	unlockProfile: mocks.unlockProfile,
	profileCookieName: (slug: string) => `p_${slug}`,
}))
vi.mock("@/lib/api/payments", () => ({
	createPayment: mocks.createPayment,
}))
vi.mock("@/lib/api/schedules", () => ({
	createSchedule: mocks.createSchedule,
}))
vi.mock("@/lib/api/profile", () => ({
	saveProfile: mocks.saveProfile,
	checkSlug: vi.fn(),
}))

const { updateProfileAction } = await import(
	"@/app/(app)/settings/profile-actions"
)
const { unlockAction } = await import("@/app/[slug]/actions")
const { createPaymentAction } = await import(
	"@/app/(app)/payments/actions"
)
const { saveProfileAction } = await import(
	"@/app/(app)/link/actions"
)

function form(fields: Record<string, string | string[]>) {
	const data = new FormData()
	for (const [name, value] of Object.entries(fields)) {
		for (const one of [value].flat()) {
			data.append(name, one)
		}
	}
	return data
}

beforeEach(() => vi.clearAllMocks())

describe("updateProfileAction", () => {
	it("names the name field when it is too long, without calling the API", async () => {
		const result = await updateProfileAction(
			{},
			form({ displayName: "x".repeat(71) }),
		)
		expect(result.error).toBe("settings.displayNameInvalid")
		expect(mocks.updateProfile).not.toHaveBeenCalled()
	})

	it("names the callback field when it is not an http(s) URL", async () => {
		for (const bad of ["not a url", "ftp://example.com/x"]) {
			const result = await updateProfileAction(
				{},
				form({ defaultCallbackUrl: bad }),
			)
			expect(result.error).toBe("settings.callbackUrlInvalid")
		}
		expect(mocks.updateProfile).not.toHaveBeenCalled()
	})

	it("accepts blank fields, which is how they are cleared", async () => {
		const result = await updateProfileAction({}, form({}))
		expect(result).toEqual({ saved: true })
		expect(mocks.updateProfile).toHaveBeenCalledWith({
			displayName: null,
			defaultCallbackUrl: null,
		})
	})

	it("accepts a callback with placeholders", async () => {
		const result = await updateProfileAction(
			{},
			form({
				defaultCallbackUrl: "https://example.com/hook/{token}",
			}),
		)
		expect(result.saved).toBe(true)
	})
})

describe("unlockAction", () => {
	it("rejects a code that is not six digits without asking the API", async () => {
		const result = await unlockAction(
			"mario",
			{},
			form({ passcode: "123" }),
		)
		expect(result).toEqual({ error: "invalid" })
		expect(mocks.unlockProfile).not.toHaveBeenCalled()
	})

	it("treats a slug that cannot name a profile as not found", async () => {
		await expect(
			unlockAction(
				"../admin",
				{},
				form({ passcode: "123456" }),
			),
		).rejects.toThrow("notFound")
		expect(mocks.unlockProfile).not.toHaveBeenCalled()
	})

	it("passes a well-formed code on, ignoring spaces typed in it", async () => {
		mocks.unlockProfile.mockResolvedValue({ kind: "wrong" })
		const result = await unlockAction(
			"mario",
			{},
			form({ passcode: "123 456" }),
		)
		expect(mocks.unlockProfile).toHaveBeenCalledWith(
			"mario",
			"123456",
		)
		expect(result).toEqual({ error: "wrong" })
	})
})

describe("createPaymentAction", () => {
	it("names the currency when it is not one the form offers", async () => {
		const result = await createPaymentAction(
			{},
			form({ amount: "10", currency: "XXX" }),
		)
		expect(result.error).toBe("request.errors.currency")
		expect(mocks.createPayment).not.toHaveBeenCalled()
	})
})

describe("saveProfileAction", () => {
	const valid = {
		slug: "mario",
		displayName: "Mario",
		account: "a1",
	}

	it("names the link when the slug is malformed", async () => {
		const result = await saveProfileAction(
			{},
			form({ ...valid, slug: "Mario Rossi" }),
		)
		expect(result.error).toBe("link.errors.slug")
	})

	it("names the name when it is missing", async () => {
		const result = await saveProfileAction(
			{},
			form({ ...valid, displayName: " " }),
		)
		expect(result.error).toBe("link.errors.displayName")
	})

	it("names the code when it is not six digits", async () => {
		const result = await saveProfileAction(
			{},
			form({
				...valid,
				passcodeMode: "set",
				passcode: "12",
			}),
		)
		expect(result.error).toBe("link.errors.passcode")
		expect(mocks.saveProfile).not.toHaveBeenCalled()
	})
})

describe("validation messages", () => {
	const keys = [
		"request.errors.currency",
		"settings.displayNameInvalid",
		"settings.callbackUrlInvalid",
		"settings.apiKeys.nameInvalid",
		"link.errors.slug",
		"link.errors.displayName",
		"link.errors.message",
		"link.errors.passcode",
		"profilePage.errors.invalid",
	]

	it("exist in both languages", () => {
		for (const messages of [englishMessages, italianMessages]) {
			for (const key of keys) {
				const value = key
					.split(".")
					.reduce<unknown>(
						(node, part) =>
							(node as Record<string, unknown>)?.[part],
						messages,
					)
				expect(value, key).toBeTypeOf("string")
			}
		}
	})
})
