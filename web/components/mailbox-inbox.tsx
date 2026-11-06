import { Suspense } from "react"
import { getTranslations } from "next-intl/server"

import { InboxRows } from "@/components/inbox-rows"
import { LoadFailed } from "@/components/ui/load-failed"
import { MailPart, MailPartTitle } from "@/components/mail/parts"
import { Bone } from "@/components/ui/skeleton"
import { getMailboxInbox } from "@/lib/api/connected-mailboxes"
import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	InboxEntry,
	NotificationSource,
} from "@/lib/api/types"

type Mailbox = Pick<
	ConnectedMailbox,
	"id" | "address" | "ingestAddress" | "forwardingConfirmationUrl"
>

/**
 * Everything that reached the mailbox's ingest address, and what became of
 * it: Google's confirmation to click, the forwarding test, every bank notice
 * with its outcome. The owner finishes the setup here without access to any
 * other inbox, and sees for themselves why a payment was or was not matched.
 *
 * A bank notice from a sender none of the owner's banks writes from is
 * flagged: that is a filter catching the wrong mail, and the inbox is where
 * the owner can see it.
 *
 * A body is only ever a provider's message, and it is untrusted: its From
 * header can be forged. It is shown as plain text, and the one link offered is
 * the mailbox's own confirmation URL, which the API accepts only on Google's
 * domains.
 */
export function MailboxInbox(props: InboxProps) {
	// A call of its own: the page around it should not wait for it.
	return (
		<Suspense fallback={<InboxFallback />}>
			<InboxSection {...props} />
		</Suspense>
	)
}

type InboxProps = {
	mailbox: Mailbox
	/** A read the page started early; read here when it did not. Null: unreadable. */
	entries?: Promise<InboxEntry[] | null>
	/** The bank senders on this mailbox, to tell a known sender from a stray one. */
	sources?: readonly NotificationSource[]
	/** The accounts those senders report on, which is how a message is named. */
	accounts?: readonly PayoutAccount[]
}

async function InboxSection({
	mailbox,
	entries: pending,
	sources = [],
	accounts = [],
}: InboxProps) {
	const t = await getTranslations("inbox")
	const entries = await (pending ??
		getMailboxInbox(mailbox.id).catch(() => null))

	if (entries === null) {
		return (
			<MailPart>
				<MailPartTitle>{t("title")}</MailPartTitle>
				<LoadFailed />
			</MailPart>
		)
	}

	return (
		<MailPart>
			<MailPartTitle
				aside={
					<span className="text-meta text-ink-600">
						{t("count", { count: entries.length })}
					</span>
				}
			>
				{t("title")}
			</MailPartTitle>
			{entries.length === 0 ? (
				<p className="border-t-1.5 border-paper-300 py-3 text-meta text-ink-700">
					{mailbox.ingestAddress
						? t("empty", {
								address: mailbox.ingestAddress,
							})
						: t("emptyNoAddress")}
				</p>
			) : (
				<InboxRows
					rows={entries.map((entry) => ({
						entry,
						mailbox,
					}))}
					sources={sources}
					accounts={accounts}
				/>
			)}
			<p className="border-t-1.5 border-paper-300 pt-2.5 text-meta text-ink-700">
				{t("privacy")}
			</p>
		</MailPart>
	)
}

function InboxFallback() {
	return (
		<MailPart>
			<Bone className="h-16 w-full" />
		</MailPart>
	)
}
