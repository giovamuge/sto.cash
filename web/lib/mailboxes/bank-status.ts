import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"

/**
 * What a bank's link to its email amounts to, as the owner should read it.
 *
 * "Receiving" only once the bank's own mail has come through: the probe that
 * connected the email proved the forwarding and the filter's test marker, not
 * that the filter catches this bank's sender. Until that first notification
 * the honest word is "waiting", not "connected".
 */
export type BankStatus =
	"setup" | "waiting" | "receiving" | "disconnected"

export function bankStatus(
	source: Pick<NotificationSource, "state" | "firstNotificationAt">,
	mailbox: Pick<ConnectedMailbox, "state"> | undefined,
): BankStatus {
	if (mailbox?.state === "Disconnected") {
		return "disconnected"
	}
	if (source.state !== "Connected") {
		return "setup"
	}
	return source.firstNotificationAt ? "receiving" : "waiting"
}

/**
 * Where detection stands for one account: null when nothing watches it,
 * otherwise the status of the source it points at.
 */
export function accountStatus(
	account: { notificationSourceId: string | null },
	sources: readonly NotificationSource[],
	mailboxes: readonly ConnectedMailbox[],
): BankStatus | null {
	const source = sources.find(
		(candidate) => candidate.id === account.notificationSourceId,
	)
	if (!source) {
		return null
	}

	return bankStatus(
		source,
		mailboxes.find(
			(mailbox) => mailbox.id === source.connectedMailboxId,
		),
	)
}
