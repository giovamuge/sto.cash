import Link from "next/link"
import { Suspense } from "react"
import { getFormatter, getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"
import { Tag } from "@/components/ui/pill"
import { LoadFailed } from "@/components/ui/load-failed"
import { Section } from "@/components/ui/section"
import { SectionSkeleton } from "@/components/ui/skeleton"
import { getMailboxInbox } from "@/lib/api/connected-mailboxes"
import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	InboxEntry,
	NotificationSource,
} from "@/lib/api/types"

/** Reconciliation outcomes, grouped into what the owner needs to know. */
const OUTCOME: Record<
	string,
	"settled" | "review" | "notATransaction"
> = {
	Matched: "settled",
	AlreadyPaid: "settled",
	ReviewRequired: "review",
	Ambiguous: "review",
	NotATransaction: "notATransaction",
}

type Mailbox = Pick<
	ConnectedMailbox,
	"id" | "address" | "ingestAddress" | "forwardingConfirmationUrl"
>

type AccountName = Pick<
	PayoutAccount,
	"displayName" | "notificationSourceId"
>

/** One message, with the email it reached. */
export type InboxRow = { entry: InboxEntry; mailbox: Mailbox }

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
		<Suspense fallback={<SectionSkeleton />}>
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
	accounts?: readonly AccountName[]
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
			<Section title={t("title").toUpperCase()}>
				<LoadFailed />
			</Section>
		)
	}

	return (
		<Section
			title={t("title").toUpperCase()}
			aside={
				<span className="font-normal">
					{t("count", { count: entries.length })}
				</span>
			}
		>
			{entries.length === 0 ? (
				<p className="p-4 text-xs text-ink-700">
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
			<p className="border-t-2 border-dashed border-paper-400 px-4 py-2 text-xs text-ink-700">
				{t("privacy")}
			</p>
		</Section>
	)
}

/**
 * The messages themselves, newest first as given. Shared by one email's inbox
 * and the page that lists every email's together, which names the email on
 * each row.
 */
export async function InboxRows({
	rows,
	sources,
	accounts,
	showMailbox = false,
}: {
	rows: readonly InboxRow[]
	sources: readonly NotificationSource[]
	accounts: readonly AccountName[]
	showMailbox?: boolean
}) {
	const t = await getTranslations("inbox")
	const format = await getFormatter()

	return (
		<ul>
			{rows.map(({ entry, mailbox }) => {
				const origin = [
					showMailbox ? mailbox.address : null,
					accountsOf(entry, accounts),
				]
					.filter(Boolean)
					.join(" · ")
				return (
					<li
						key={entry.id}
						className="flex flex-col gap-2 border-b border-paper-300 px-4 py-3 last:border-b-0"
					>
						<div className="flex flex-wrap items-start justify-between gap-2">
							<div className="min-w-0">
								<p className="truncate text-sm font-bold">
									{entry.subject ?? t("noSubject")}
								</p>
								<p className="truncate text-xs text-ink-700">
									{origin ? `${origin} · ` : null}
									{entry.from} ·{" "}
									{format.dateTime(
										new Date(entry.receivedAt),
										{
											dateStyle: "short",
											timeStyle: "short",
										},
									)}
								</p>
							</div>
							<div className="flex flex-wrap gap-1.5">
								{unrecognised(entry, sources) ? (
									<Tag className="bg-ember-600 text-paper-50">
										{t("unknownSender")}
									</Tag>
								) : null}
								<Tag
									className={
										verdict(entry) === "settled"
											? "bg-moss text-paper-50"
											: undefined
									}
								>
									{label(entry, t)}
								</Tag>
							</div>
						</div>

						{entry.paymentId ? (
							<Link
								href={`/payments/${entry.paymentId}`}
								className="w-fit text-xs font-bold"
							>
								{t("openPayment")} →
							</Link>
						) : null}

						{entry.kind === "ProviderMessage" ? (
							<ProviderMessage
								entry={entry}
								confirmationUrl={
									mailbox.forwardingConfirmationUrl
								}
								t={t}
							/>
						) : null}
					</li>
				)
			})}
		</ul>
	)
}

type Translate = Awaited<ReturnType<typeof getTranslations<"inbox">>>

function ProviderMessage({
	entry,
	confirmationUrl,
	t,
}: {
	entry: InboxEntry
	confirmationUrl: string | null
	t: Translate
}) {
	return (
		<div className="flex flex-col gap-2">
			{confirmationUrl ? (
				<ButtonLink
					href={confirmationUrl}
					target="_blank"
					rel="noopener noreferrer"
					variant="honey"
					size="sm"
					className="w-fit"
				>
					{t("openConfirmation")} ↗
				</ButtonLink>
			) : null}
			{entry.body ? (
				<details className="rounded-tile border-2 border-dashed border-paper-400 bg-paper-100 p-3">
					<summary className="cursor-pointer text-xs font-bold">
						{t("readMessage")}
					</summary>
					<p className="mt-2 text-xs text-ink-700">
						{t("untrusted")}
					</p>
					<pre className="mt-2 max-h-80 overflow-auto whitespace-pre-wrap break-words font-mono text-xs">
						{entry.body}
					</pre>
				</details>
			) : null}
		</div>
	)
}

/**
 * The accounts a message reports on, by name: the owner thinks in accounts,
 * and a bank's notice rarely says which of its accounts it means, so every
 * account sharing the sender is named.
 */
function accountsOf(
	entry: InboxEntry,
	accounts: readonly AccountName[],
) {
	if (!entry.notificationSourceId) {
		return null
	}
	const names = accounts
		.filter(
			(account) =>
				account.notificationSourceId ===
				entry.notificationSourceId,
		)
		.map((account) => account.displayName)
	return names.length > 0 ? names.join(", ") : null
}

/**
 * A bank notice from a sender no account's bank writes from. Entries recorded before the source
 * was tracked carry no id either, so a sender that still matches one of the
 * banks by domain is not flagged.
 */
function unrecognised(
	entry: InboxEntry,
	sources: readonly NotificationSource[],
) {
	if (
		(entry.kind !== "Notification" &&
			entry.kind !== "Unreadable") ||
		entry.notificationSourceId
	) {
		return false
	}
	const from = entry.from.toLowerCase()
	return !sources.some((source) =>
		from.endsWith(
			source.senderPattern.toLowerCase().replace(/^@/, ""),
		),
	)
}

function verdict(entry: InboxEntry) {
	return entry.kind === "Notification"
		? (OUTCOME[entry.outcome ?? ""] ?? "unmatched")
		: null
}

function label(entry: InboxEntry, t: Translate) {
	const outcome = verdict(entry)
	return outcome
		? t(`outcome.${outcome}`)
		: t(
				`kind.${entry.kind as Exclude<InboxEntry["kind"], "Notification">}`,
			)
}
