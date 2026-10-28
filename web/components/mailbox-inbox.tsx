import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"
import { Tag } from "@/components/ui/pill"
import { Section } from "@/components/ui/section"
import { getMailboxInbox } from "@/lib/api/connected-mailboxes"
import type { ConnectedMailbox, InboxEntry } from "@/lib/api/types"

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

/**
 * Everything that reached the mailbox's ingest address, and what became of
 * it: Google's confirmation to click, the forwarding test, every bank notice
 * with its outcome. The owner finishes the setup here without access to any
 * other inbox, and sees for themselves why a payment was or was not matched.
 *
 * A body is only ever a provider's message, and it is untrusted: its From
 * header can be forged. It is shown as plain text, and the one link offered is
 * the mailbox's own confirmation URL, which the API accepts only on Google's
 * domains.
 */
export async function MailboxInbox({
	mailbox,
}: {
	mailbox: Pick<
		ConnectedMailbox,
		"id" | "ingestAddress" | "forwardingConfirmationUrl"
	>
}) {
	const t = await getTranslations("inbox")
	const format = await getFormatter()
	const entries = await getMailboxInbox(mailbox.id).catch(
		() => null,
	)

	if (entries === null) {
		return null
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
				<ul>
					{entries.map((entry) => (
						<li
							key={entry.id}
							className="flex flex-col gap-2 border-b border-paper-300 px-4 py-3 last:border-b-0"
						>
							<div className="flex flex-wrap items-start justify-between gap-2">
								<div className="min-w-0">
									<p className="truncate text-sm font-bold">
										{entry.subject ??
											t("noSubject")}
									</p>
									<p className="truncate text-xs text-ink-700">
										{entry.from} ·{" "}
										{format.dateTime(
											new Date(
												entry.receivedAt,
											),
											{
												dateStyle: "short",
												timeStyle: "short",
											},
										)}
									</p>
								</div>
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
					))}
				</ul>
			)}
			<p className="border-t-2 border-dashed border-paper-400 px-4 py-2 text-xs text-ink-700">
				{t("privacy")}
			</p>
		</Section>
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
