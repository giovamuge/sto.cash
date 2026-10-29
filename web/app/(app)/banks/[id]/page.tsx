import Link from "next/link"
import { notFound } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { removeBankAction } from "@/app/(app)/banks/actions"
import { TemplateSection } from "@/app/(app)/banks/[id]/template-section"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { CopyButton } from "@/components/copy-button"
import { FilterInstructions } from "@/components/filter-instructions"
import { PollStatus } from "@/components/poll-status"
import { BankStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { OutputSection, Section } from "@/components/ui/section"
import { ApiError } from "@/lib/api/client"
import { getConnectedMailbox } from "@/lib/api/connected-mailboxes"
import {
	getNotificationSource,
	getSourceFilter,
	listTemplates,
} from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { bankStatus } from "@/lib/mailboxes/bank-status"
import { forwardingKindOf } from "@/lib/mailboxes/forwarding-kind"

const FILTER_HELP = {
	Gmail: "gmailHelp",
	Sieve: "sieveHelp",
	Manual: "manualHelp",
} as const

/**
 * One bank: which email it writes to, whether its own mail has come through,
 * the filter that forwards it, and its notification formats. Right after it
 * was added to an email already connected, the page leads with that bank's
 * own filter — the one thing left to do.
 */
export default async function BankPage({
	params,
	searchParams,
}: {
	params: Promise<{ id: string }>
	searchParams: Promise<{ added?: string }>
}) {
	const t = await getTranslations("banks")
	const common = await getTranslations("common")
	const { id } = await params
	const added = (await searchParams).added === "1"

	const source = await getNotificationSource(id).catch((error) => {
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})

	// Independent of each other; fetched together so the page costs one round
	// trip rather than four sequential ones.
	const [filter, templates, accounts, mailbox] = await Promise.all([
		getSourceFilter(id).catch(() => null),
		listTemplates(id).catch(() => []),
		listPayoutAccounts().catch(() => []),
		getConnectedMailbox(source.connectedMailboxId).catch(
			() => null,
		),
	])

	const linked = accounts.find(
		(account) => account.id === source.payoutAccountId,
	)
	const status = bankStatus(source, mailbox ?? undefined)
	const kind = mailbox ? forwardingKindOf(mailbox) : null

	return (
		<>
			<PageHeader
				title={source.displayName}
				subtitle={t("detailSubtitle")}
				aside={<PollStatus />}
			/>

			<PageBody>
				<div>
					<ButtonLink
						href="/banks"
						variant="outline"
						size="sm"
					>
						← {t("backToSources")}
					</ButtonLink>
				</div>

				{added && mailbox?.ingestAddress ? (
					<Section title={t("added.title").toUpperCase()}>
						<div className="flex flex-col gap-4 p-4 sm:p-6">
							<p className="text-sm">
								{t("added.hint")}
							</p>
							<FilterInstructions
								kind={kind ?? "Other"}
								ingestAddress={mailbox.ingestAddress}
								senders={[source.senderPattern]}
								download={`/banks/${source.id}/filter`}
								text={filter}
							/>
						</div>
					</Section>
				) : null}

				<Section
					title={t("senderStrip").toUpperCase()}
					aside={
						<BankStatusBadge
							status={status}
							label={t(`status.${status}`)}
						/>
					}
				>
					<dl className="grid gap-x-6 gap-y-3 p-4 sm:grid-cols-3">
						<Detail label={t("senderPattern")} mono>
							{source.senderPattern}
						</Detail>
						<Detail label={t("mailboxAddress")}>
							{mailbox ? (
								<Link href={`/email/${mailbox.id}`}>
									{mailbox.address}
								</Link>
							) : (
								"—"
							)}
						</Detail>
						<Detail label={t("linkedAccount")}>
							{linked?.displayName ??
								t("noLinkedAccount")}
						</Detail>
					</dl>
					<div className="flex flex-wrap items-center gap-3 border-t-2 border-dashed border-paper-400 bg-paper-200 p-4">
						<p className="min-w-0 flex-1 text-xs text-ink-700">
							{t(`statusHint.${status}`)}
						</p>
						{status === "setup" && mailbox ? (
							<ButtonLink
								href={`/email/connect?mailbox=${mailbox.id}`}
								variant="honey"
								size="sm"
							>
								{t("finish")} →
							</ButtonLink>
						) : null}
					</div>
				</Section>

				{filter && !added ? (
					<OutputSection
						title={`${t("filter.title").toUpperCase()} — ${source.filterFormat}`}
						aside={
							<span className="flex items-center gap-3 text-honey">
								{t(
									`filter.${FILTER_HELP[source.filterFormat]}`,
								)}
								<CopyButton
									value={filter}
									label={common("copy")}
									copiedLabel={common("copied")}
									variant="honey"
									size="xs"
								/>
							</span>
						}
					>
						<pre
							tabIndex={0}
							aria-label={t("filter.title")}
							className="overflow-x-auto p-4 font-mono text-xs leading-relaxed text-paper-300"
						>
							{filter}
						</pre>
					</OutputSection>
				) : null}

				<TemplateSection
					sourceId={source.id}
					templates={templates}
				/>

				<Section title={t("remove.title").toUpperCase()}>
					<div className="flex flex-wrap items-center gap-3 p-4">
						<p className="min-w-0 flex-1 text-xs text-ink-700">
							{t("remove.hint")}
						</p>
						<ConfirmSubmit
							action={removeBankAction}
							fields={{ id: source.id }}
							label={t("remove.button")}
							confirm={t("remove.confirm")}
							keep={t("remove.keep")}
						/>
					</div>
				</Section>
			</PageBody>
		</>
	)
}

function Detail({
	label,
	mono,
	children,
}: {
	label: string
	mono?: boolean
	children: React.ReactNode
}) {
	return (
		<div>
			<dt className="micro-label">{label}</dt>
			<dd
				className={
					mono
						? "mt-1 break-all font-mono text-xs"
						: "mt-1 break-words text-xs"
				}
			>
				{children}
			</dd>
		</div>
	)
}
