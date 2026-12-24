import Link from "next/link"
import { notFound } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"

import { CopyButton } from "@/components/copy-button"
import { lookOf } from "@/lib/mailboxes/message-look"
import {
	MailPart,
	MailSection,
	underlineLink,
} from "@/components/mail/parts"
import { StatusLabel } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { formatAge } from "@/lib/age"
import { ApiError } from "@/lib/api/client"
import {
	getConnectedMailbox,
	getMailboxInbox,
} from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { formatMoment } from "@/lib/format"
import { isUnrecognised } from "@/lib/mailboxes/inbox"
import { linkIndex } from "@/lib/mailboxes/links"

/**
 * One message of the sto.cash inbox: who sent it, what StoCash did with it and
 * — only for a provider's message — its text. A bank notice's text is never
 * kept. A body is untrusted (its From header can be forged): it is plain text,
 * never links, and the one link offered is the mailbox's own confirmation URL,
 * which the API accepts only on Google's domains.
 */
export default async function MessagePage({
	params,
}: {
	params: Promise<{ id: string; entry: string }>
}) {
	const t = await getTranslations("inbox")
	const common = await getTranslations("common")
	const age = await getTranslations("age")
	const format = await getFormatter()
	const { id, entry: entryId } = await params

	const [mailbox, entries, sources] = await Promise.all([
		getConnectedMailbox(id).catch((error) => {
			if (error instanceof ApiError && error.isNotFound) {
				notFound()
			}
			throw error
		}),
		getMailboxInbox(id),
		listNotificationSources().catch(() => []),
	])
	const entry = entries.find(
		(candidate) => candidate.id === entryId,
	)
	if (!entry) {
		notFound()
	}

	const unknown = isUnrecognised(
		entry,
		linkIndex({ accounts: [], sources }).sourcesOn(mailbox.id),
	)
	const look = lookOf({ entry, mailbox }, unknown, t)
	const confirmation =
		entry.kind === "ProviderMessage"
			? mailbox.forwardingConfirmationUrl
			: null
	const code =
		entry.kind === "ProviderMessage"
			? mailbox.forwardingConfirmationCode
			: null
	const note = unknown
		? t("note.unknown")
		: entry.kind === "VerificationProbe"
			? t("note.probe")
			: entry.kind === "Unreadable"
				? t("note.unreadable")
				: null

	const facts = [
		[t("fact.from"), entry.from],
		[t("fact.to"), mailbox.ingestAddress ?? mailbox.address],
		[
			t("fact.received"),
			formatMoment(format, entry.receivedAt, "moment"),
		],
	] as const

	return (
		<>
			<PageHeader
				title={t("messageTitle")}
				back={{ href: "/inbox", label: t("back") }}
			/>

			<PageBody width="narrow">
				<MailSection className="flex flex-col gap-3.5 px-5 pb-5 pt-4.5">
					<div>
						<h2 className="text-callout font-bold leading-snug">
							{entry.subject ?? t("noSubject")}
						</h2>
						<p className="mt-1 text-meta text-ink-600">
							{entry.from} →{" "}
							{mailbox.ingestAddress ?? mailbox.address}{" "}
							·{" "}
							{t("ago", {
								age: formatAge(age, entry.receivedAt),
							})}
						</p>
					</div>

					<MailPart className="flex flex-col gap-2.5 pb-3.5">
						<StatusLabel
							tone={look.tone}
							className="w-fit"
						>
							{look.label}
						</StatusLabel>

						{confirmation ? (
							<>
								<p className="text-body font-semibold">
									{t("confirmText")}
								</p>
								<div className="flex flex-wrap items-center gap-x-4.5 gap-y-2.5">
									<ButtonLink
										href={confirmation}
										target="_blank"
										rel="noopener noreferrer"
										variant="honey"
									>
										{t("openConfirmation")} ↗
									</ButtonLink>
									<Link
										href={`/inbox/${mailbox.id}`}
										className={underlineLink}
									>
										{t("seeMailbox")} ›
									</Link>
								</div>
							</>
						) : null}
						{code ? (
							<p className="flex flex-wrap items-center gap-x-2.5 gap-y-1.5 text-meta">
								<span className="text-ink-600">
									{t("orCode")}
								</span>
								<code className="font-mono font-bold">
									{code}
								</code>
								<CopyButton
									value={code}
									label={common("copy")}
									copiedLabel={common("copied")}
									accessibleLabel={common(
										"copyNamed",
										{
											name: code,
										},
									)}
									size="xs"
								/>
							</p>
						) : null}
						{note ? (
							<p className="text-meta text-ink-700">
								{note}
							</p>
						) : null}
						{entry.paymentId ? (
							<Link
								href={`/payments/${entry.paymentId}`}
								className={`${underlineLink} w-fit`}
							>
								{t("openPayment")} ›
							</Link>
						) : null}
					</MailPart>

					<dl className="border-t-2 border-ink">
						{facts.map(([label, value]) => (
							<div
								key={label}
								className="flex items-center gap-3 border-b-1.5 border-paper-300 py-2.5"
							>
								<dt className="w-28 shrink-0 text-meta text-ink-600">
									{label}
								</dt>
								<dd className="min-w-0 flex-1 truncate text-meta font-semibold">
									{value}
								</dd>
							</div>
						))}
					</dl>

					{entry.body ? (
						<>
							<p className="text-meta text-ink-700">
								{t("untrusted")}
							</p>
							<pre className="max-h-[32rem] overflow-auto whitespace-pre-wrap break-words rounded-tile bg-paper-150 p-3.5 font-mono text-xs leading-relaxed text-ink">
								{entry.body}
							</pre>
						</>
					) : null}
				</MailSection>
			</PageBody>
		</>
	)
}
