import { notFound } from "next/navigation"
import { getTranslations } from "next-intl/server"
import { SubmitButton } from "@/components/submit-button"

import { sendSourceProbeAction } from "@/app/(app)/banks/actions"
import { TemplateSection } from "@/app/(app)/banks/[id]/template-section"
import { MailboxInbox } from "@/components/mailbox-inbox"
import { CopyButton } from "@/components/copy-button"
import { PollStatus } from "@/components/poll-status"
import { ConnectionStateBadge } from "@/components/ui/badge"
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

const FILTER_HELP = {
	Gmail: "gmailHelp",
	Sieve: "sieveHelp",
	Manual: "manualHelp",
} as const

export default async function BankPage({
	params,
}: {
	params: Promise<{ id: string }>
}) {
	const t = await getTranslations("banks")
	const common = await getTranslations("common")
	const { id } = await params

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

				<Section
					title={t("senderStrip").toUpperCase()}
					aside={
						<ConnectionStateBadge
							state={source.state}
							label={t(`state.${source.state}`)}
						/>
					}
				>
					<dl className="grid gap-x-6 gap-y-3 p-4 sm:grid-cols-3">
						<Detail label={t("senderPattern")} mono>
							{source.senderPattern}
						</Detail>
						<Detail label={t("mailboxAddress")}>
							{mailbox?.address ?? "—"}
						</Detail>
						<Detail label={t("ingestAddress")} mono>
							{mailbox?.ingestAddress ?? "—"}
						</Detail>
						<Detail label={t("linkedAccount")}>
							{linked?.displayName ??
								t("noLinkedAccount")}
						</Detail>
					</dl>

					{mailbox && mailbox.state !== "Connected" ? (
						<div className="border-t-2 border-dashed border-paper-400 bg-paper-200 p-4">
							{mailbox.forwardingConfirmationCode ? (
								<>
									<p className="text-xs text-ink-700">
										{t("confirmationHint")}
									</p>
									<div className="mt-2 flex flex-wrap items-center gap-3">
										<code className="font-mono text-sm text-ink-900">
											{
												mailbox.forwardingConfirmationCode
											}
										</code>
										<CopyButton
											value={
												mailbox.forwardingConfirmationCode
											}
											label={common("copy")}
											copiedLabel={common(
												"copied",
											)}
											variant="honey"
											size="xs"
										/>
										{mailbox.forwardingConfirmationUrl ? (
											<ButtonLink
												href={
													mailbox.forwardingConfirmationUrl
												}
												variant="outline"
												size="sm"
											>
												{t(
													"confirmationOpen",
												)}
											</ButtonLink>
										) : null}
									</div>
								</>
							) : (
								<p className="text-xs text-ink-700">
									{mailbox.forwardingBlocked
										? t("forwardingBlocked")
										: t("confirmationWaiting")}
								</p>
							)}
						</div>
					) : null}

					{source.state === "Pending" ? (
						<div className="flex flex-wrap items-center gap-3 border-t-2 border-dashed border-paper-400 bg-paper-200 p-4">
							<p className="flex-1 text-xs text-ink-700">
								{t("awaitingProbeHint")}
							</p>
							<form action={sendSourceProbeAction}>
								<input
									type="hidden"
									name="id"
									value={source.id}
								/>
								<SubmitButton
									variant="honey"
									size="sm"
								>
									{t("resendProbe")}
								</SubmitButton>
							</form>
						</div>
					) : null}
				</Section>

				{mailbox ? <MailboxInbox mailbox={mailbox} /> : null}

				{filter ? (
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
						<pre className="overflow-x-auto p-4 font-mono text-xs leading-relaxed text-paper-300">
							{filter}
						</pre>
					</OutputSection>
				) : null}

				<TemplateSection
					sourceId={source.id}
					templates={templates}
				/>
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
