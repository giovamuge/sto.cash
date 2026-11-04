import { describe, expect, it } from "vitest"

import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"
import { linkIndex } from "@/lib/mailboxes/links"

const account = (id: string, sourceId: string | null) =>
	({ id, notificationSourceId: sourceId }) as PayoutAccount
const source = (
	id: string,
	mailboxId: string,
	overrides: Partial<NotificationSource> = {},
) =>
	({
		id,
		connectedMailboxId: mailboxId,
		state: "Connected",
		firstNotificationAt: "2026-10-29",
		...overrides,
	}) as NotificationSource
const mailbox = (id: string, state: ConnectedMailbox["state"]) =>
	({ id, state }) as ConnectedMailbox

describe("linkIndex", () => {
	const index = linkIndex({
		accounts: [
			account("a1", "s1"),
			account("a2", "s1"),
			account("a3", null),
			account("a4", "s3"),
		],
		sources: [
			source("s1", "m1"),
			source("s2", "m1"),
			source("s3", "m2"),
		],
		mailboxes: [
			mailbox("m1", "Connected"),
			mailbox("m2", "Disconnected"),
		],
	})

	it("finds an account's source and a source's accounts", () => {
		expect(index.sourceOf(account("a1", "s1"))?.id).toBe("s1")
		expect(index.sourceOf(account("a3", null))).toBeUndefined()
		expect(index.accountsOf("s1").map((a) => a.id)).toEqual([
			"a1",
			"a2",
		])
		expect(index.accountsOf("s2")).toEqual([])
	})

	it("reads detection through the source and its email", () => {
		expect(index.statusOf(account("a1", "s1"))).toBe("receiving")
		expect(index.statusOf(account("a4", "s3"))).toBe(
			"disconnected",
		)
		expect(index.statusOf(account("a3", null))).toBeNull()
	})

	it("says what one email carries, in the owner's order", () => {
		const here = index.on("m1")

		expect(here.sources.map((s) => s.id)).toEqual(["s1", "s2"])
		expect(here.linked.map((l) => l.account.id)).toEqual([
			"a1",
			"a2",
		])
		expect(here.unlinked.map((s) => s.id)).toEqual(["s2"])
		expect(
			index.on("m2").linked.map((l) => l.account.id),
		).toEqual(["a4"])
	})
})
