import { describe, expect, it } from "vitest"

import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"
import { todoOf } from "@/lib/home/todo"

const account = (id: string, sourceId: string | null) =>
	({ id, notificationSourceId: sourceId }) as PayoutAccount
const mailbox = (
	id: string,
	state: ConnectedMailbox["state"],
	method: ConnectedMailbox["method"] = "Forwarding",
) => ({ id, state, method }) as ConnectedMailbox
const source = (id: string, mailboxId: string) =>
	({
		id,
		connectedMailboxId: mailboxId,
		state: "Connected",
		firstNotificationAt: "2026-10-29",
	}) as NotificationSource

const published = { isPublished: true }
const ids = (todo: ReturnType<typeof todoOf>) =>
	todo.missing.map((m) => m.id)

describe("todoOf", () => {
	it("is empty when everything is set up", () => {
		const todo = todoOf({
			user: { emailVerified: true },
			accounts: [account("a1", "s1")],
			mailboxes: [mailbox("m1", "Connected")],
			sources: [source("s1", "m1")],
			profile: published,
		})
		expect(todo.missing).toEqual([])
		expect(todo).toMatchObject({ total: 5, done: 5 })
	})

	it("lists a new owner's gaps in order", () => {
		const todo = todoOf({
			user: { emailVerified: false },
			accounts: [],
			mailboxes: [],
			sources: [],
			profile: null,
		})
		expect(ids(todo)).toEqual([
			"verifyEmail",
			"account",
			"mailbox",
			"link",
		])
		expect(todo).toMatchObject({ total: 4, done: 0 })
	})

	it("resumes an unfinished mailbox", () => {
		const todo = todoOf({
			user: { emailVerified: true },
			accounts: [account("a1", null)],
			mailboxes: [mailbox("m2", "Pending")],
			sources: [],
			profile: published,
		})
		expect(todo.missing[0]).toMatchObject({
			id: "mailbox",
			resume: true,
			href: "/inbox/connect?mailbox=m2",
		})
	})

	it("counts accounts nothing watches, once a mailbox is connected", () => {
		const todo = todoOf({
			user: { emailVerified: true },
			accounts: [
				account("a1", "s1"),
				account("a2", null),
				account("a3", null),
			],
			mailboxes: [mailbox("m1", "Connected")],
			sources: [source("s1", "m1")],
			profile: published,
		})
		expect(todo.missing).toEqual([
			{
				id: "recognition",
				href: "/payout-methods/a2",
				count: 2,
				resume: false,
			},
		])
	})

	it("treats an unpublished link as missing", () => {
		const todo = todoOf({
			user: { emailVerified: true },
			accounts: [account("a1", null)],
			mailboxes: [mailbox("m1", "Connected")],
			sources: [source("s1", "m1")],
			profile: { isPublished: false },
		})
		expect(ids(todo)).toEqual(["recognition", "link"])
	})

	it("claims nothing about what it could not read", () => {
		const todo = todoOf({
			user: { emailVerified: true },
			accounts: [account("a1", null)],
			mailboxes: undefined,
			sources: undefined,
			profile: undefined,
		})
		expect(todo.missing).toEqual([])
		expect(todo).toMatchObject({ total: 2, done: 2 })
	})
})
