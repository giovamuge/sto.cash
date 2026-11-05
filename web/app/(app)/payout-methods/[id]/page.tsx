import { connectUrl } from "@/lib/mailboxes/connect-url"
import Link from "next/link"
import { notFound } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { AccountManager } from "@/app/(app)/payout-methods/[id]/account-manager"
import { disableDetectionAction } from "@/app/(app)/payout-methods/[id]/actions"
import { DetectionForm } from "@/app/(app)/payout-methods/[id]/detection-form"
import { TemplateSection } from "@/app/(app)/payout-methods/[id]/template-section"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { PollStatus } from "@/components/poll-status"
import { BankStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import {
	listNotificationSources,
	listTemplates,
} from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { BANK_CATALOG } from "@/lib/banks/catalog"
import { suggestCatalogBank } from "@/lib/banks/suggest"
import { bankStatus } from "@/lib/mailboxes/bank-status"
import { linkIndex } from "@/lib/mailboxes/links"

/**
 * One account and whether payments into it are noticed on their own. The
 * owner meets detection here, on the account, never as a bank: the bank's
 * sender behind it is shared with any other account at that bank on the same
 * email, because its mail rarely says which of them the money reached.
 */
export default async function AccountPage({
	params,
}: {
	params: Promise<{ id: string }>
}) {
	const t = await getTranslations("account")
	const { id } = await params

	const [accounts, sources, mailboxes] = await Promise.all([
		listPayoutAccounts(),
		listNotificationSources().catch(() => []),
		listConnectedMailboxes().catch(() => []),
	])
	const account = accounts.find((candidate) => candidate.id === id)
	if (!account) {
		notFound()
	}

	const links = linkIndex({ accounts, sources, mailboxes })
	const source = links.sourceOf(account)
	const mailbox = source ? links.mailboxOf(source) : undefined
	const sharedWith = source
		? links
				.accountsOf(source.id)
				.filter((other) => other.id !== account.id)
				.map((other) => other.displayName)
		: []
	const templates = source
		? await listTemplates(source.id).catch(() => [])
		: []
	const status = source ? bankStatus(source, mailbox) : null

	return (
		<>
			<PageHeader
				title={account.displayName}
				subtitle={t("subtitle")}
				back={{ href: "/payout-methods", label: t("back") }}
				aside={<PollStatus />}
			/>

			<PageBody>
				<Section title={t("manage")}>
					<AccountManager account={account} />
				</Section>

				<Section
					title={t("detection.title")}
					aside={
						status ? (
							<BankStatusBadge
								status={status}
								label={t(
									`detection.status.${status}`,
								)}
							/>
						) : null
					}
				>
					{source ? (
						<div className="flex flex-col gap-3 p-4">
							<p className="text-body">
								{t.rich("detection.on", {
									email: () =>
										mailbox ? (
											<Link
												href={`/inbox/${mailbox.id}`}
											>
												{mailbox.address}
											</Link>
										) : (
											"—"
										),
								})}
							</p>
							<p className="text-meta text-ink-600">
								{t(`detection.statusHint.${status!}`)}
							</p>
							{sharedWith.length > 0 ? (
								<p className="rounded-tile border-2 border-dashed border-paper-400 bg-paper-150 px-3 py-2 text-meta text-ink-600">
									{t("detection.shared", {
										accounts:
											sharedWith.join(", "),
									})}
								</p>
							) : null}
							<div className="flex flex-wrap items-center gap-3">
								{status === "setup" && mailbox ? (
									<ButtonLink
										href={connectUrl({
											mailbox: mailbox.id,
											account: account.id,
										})}
										variant="honey"
										size="sm"
									>
										{t("detection.finish")} →
									</ButtonLink>
								) : null}
								<span className="flex-1" />
								<ConfirmSubmit
									action={disableDetectionAction}
									fields={{ account: account.id }}
									label={t("detection.disable")}
									confirm={t(
										"detection.disableConfirm",
									)}
									keep={t("detection.keep")}
								/>
							</div>
						</div>
					) : (
						<div className="flex flex-col gap-4 p-4">
							<p className="text-body">
								{t("detection.off")}
							</p>
							{mailboxes.length > 0 ? (
								<DetectionForm
									accountId={account.id}
									mailboxes={mailboxes.map(
										(entry) => ({
											id: entry.id,
											label: entry.address,
										}),
									)}
									banks={BANK_CATALOG.map(
										(bank) => ({
											id: bank.id,
											label: bank.name,
										}),
									)}
									suggestedBank={suggestCatalogBank(
										account,
									)}
								/>
							) : null}
							<ButtonLink
								href={connectUrl({
									account: account.id,
								})}
								variant={
									mailboxes.length > 0
										? "outline"
										: undefined
								}
								size="sm"
								className="w-fit"
							>
								+ {t("detection.connectEmail")}
							</ButtonLink>
						</div>
					)}
				</Section>

				{source ? (
					<TemplateSection
						sourceId={source.id}
						templates={templates}
					/>
				) : null}
			</PageBody>
		</>
	)
}
