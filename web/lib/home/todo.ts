import type { PayoutAccount } from "@/lib/api/payouts"
import type { Profile } from "@/lib/api/profile"
import type {
	ConnectedMailbox,
	NotificationSource,
	User,
} from "@/lib/api/types"
import { connectUrl } from "@/lib/mailboxes/connect-url"
import { linkIndex } from "@/lib/mailboxes/links"

export type TodoId =
	"verifyEmail" | "account" | "mailbox" | "recognition" | "link"

export type TodoItem = {
	id: TodoId
	/** Where it is fixed; the email check is a form, not a place. */
	href: string | null
	/** Accounts concerned, for the recognition item. */
	count: number
	/** The mailbox item resumes an unfinished setup rather than starting one. */
	resume: boolean
}

export type Todo = {
	missing: TodoItem[]
	/** Items that could be evaluated, done or not. */
	total: number
	done: number
}

function item(
	id: TodoId,
	href: string | null,
	extra: Partial<Pick<TodoItem, "count" | "resume">> = {},
): TodoItem {
	return { id, href, count: 0, resume: false, ...extra }
}

/**
 * What is left to set up, from what the API says. A source that could not be
 * read is `undefined`: its items are left out of the list and of the count
 * rather than reported as missing, so an outage never says "you have not done
 * this". `profile` is null when the owner has none yet — a real answer.
 */
export function todoOf({
	user,
	accounts,
	mailboxes,
	sources,
	profile,
}: {
	user: Pick<User, "emailVerified">
	accounts: readonly PayoutAccount[]
	mailboxes: readonly ConnectedMailbox[] | undefined
	sources: readonly NotificationSource[] | undefined
	profile: Pick<Profile, "isPublished"> | null | undefined
}): Todo {
	const missing: TodoItem[] = []
	let total = 2

	if (!user.emailVerified) {
		missing.push(item("verifyEmail", null))
	}
	if (accounts.length === 0) {
		missing.push(item("account", "/payout-methods/new"))
	}

	const connected = mailboxes?.some(
		(mailbox) => mailbox.state === "Connected",
	)
	if (mailboxes) {
		total += 1
		if (!connected) {
			const unfinished = mailboxes.find(
				(mailbox) =>
					mailbox.method === "Forwarding" &&
					mailbox.state === "Pending",
			)
			missing.push(
				unfinished
					? item(
							"mailbox",
							connectUrl({ mailbox: unfinished.id }),
							{ resume: true },
						)
					: item("mailbox", "/inbox/connect"),
			)
		}
	}

	if (connected && sources && accounts.length > 0) {
		total += 1
		const index = linkIndex({ accounts, sources, mailboxes })
		const unwatched = accounts.filter((account) => {
			const status = index.statusOf(account)
			return status !== "receiving" && status !== "waiting"
		})
		if (unwatched.length > 0) {
			missing.push(
				item(
					"recognition",
					`/payout-methods/${unwatched[0]!.id}`,
					{ count: unwatched.length },
				),
			)
		}
	}

	if (profile !== undefined) {
		total += 1
		if (!profile?.isPublished) {
			missing.push(item("link", "/link"))
		}
	}

	return { missing, total, done: total - missing.length }
}
