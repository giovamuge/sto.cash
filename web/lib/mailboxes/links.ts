import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"
import {
	bankStatus,
	type BankStatus,
} from "@/lib/mailboxes/bank-status"

/**
 * How the owner's accounts, the bank senders that report on them and the
 * mailboxes those senders write to point at each other, looked up by id.
 *
 * The API hands each list back on its own and each record names the next by
 * id; every page that shows two of them together used to walk the lists with
 * `find` and `filter`, once per row. Built once, the index answers each
 * question with a lookup — and every page answers it the same way.
 */
export function linkIndex({
	accounts = [],
	sources = [],
	mailboxes = [],
}: {
	accounts?: readonly PayoutAccount[]
	sources?: readonly NotificationSource[]
	mailboxes?: readonly ConnectedMailbox[]
}) {
	const sourceById = new Map(
		sources.map((source) => [source.id, source]),
	)
	const mailboxById = new Map(
		mailboxes.map((mailbox) => [mailbox.id, mailbox]),
	)
	const accountsBySource = new Map<string, PayoutAccount[]>()
	for (const account of accounts) {
		if (account.notificationSourceId) {
			accountsBySource.set(account.notificationSourceId, [
				...(accountsBySource.get(
					account.notificationSourceId,
				) ?? []),
				account,
			])
		}
	}

	function sourceOf(account: {
		notificationSourceId: string | null
	}) {
		return account.notificationSourceId
			? sourceById.get(account.notificationSourceId)
			: undefined
	}

	function accountsOf(sourceId: string): PayoutAccount[] {
		return accountsBySource.get(sourceId) ?? []
	}

	/** The bank senders configured on one mailbox. */
	function sourcesOn(mailboxId: string) {
		return sources.filter(
			(source) => source.connectedMailboxId === mailboxId,
		)
	}

	return {
		sourceOf,
		accountsOf,
		sourcesOn,

		mailboxOf: (
			source: Pick<NotificationSource, "connectedMailboxId">,
		) => mailboxById.get(source.connectedMailboxId),

		/** Where detection stands for one account: null when nothing watches it. */
		statusOf(account: {
			notificationSourceId: string | null
		}): BankStatus | null {
			const source = sourceOf(account)
			return source
				? bankStatus(
						source,
						mailboxById.get(source.connectedMailboxId),
					)
				: null
		},

		/**
		 * What one mailbox carries: its bank senders, the accounts they report on
		 * (in the owner's order, each with its sender) and the senders no
		 * account uses.
		 */
		on(mailboxId: string) {
			const here = sourcesOn(mailboxId)
			const linked = accounts.flatMap((account) => {
				const source = sourceOf(account)
				return source?.connectedMailboxId === mailboxId
					? [{ account, source }]
					: []
			})
			const unlinked = here.filter(
				(source) => accountsOf(source.id).length === 0,
			)

			return { sources: here, linked, unlinked }
		},
	}
}
