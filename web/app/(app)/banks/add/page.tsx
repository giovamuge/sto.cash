import Link from "next/link"
import { redirect } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { StepBanks } from "@/app/(app)/email/connect/step-banks"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { BANK_CATALOG } from "@/lib/banks/catalog"
import { suggestCatalogBank } from "@/lib/banks/suggest"

type Params = { mailbox?: string; account?: string }

/**
 * Adding a bank: first which email it writes to, then which bank. A new email
 * goes through connecting it, which asks for its banks itself. An email still
 * being set up is resumed rather than given a bank on the side, so its one
 * filter stays complete.
 */
export default async function AddBankPage({
	searchParams,
}: {
	searchParams: Promise<Params>
}) {
	const t = await getTranslations("banks.addFlow")
	const params = await searchParams
	const [mailboxes, sources, accounts] = await Promise.all([
		listConnectedMailboxes().catch(() => []),
		listNotificationSources().catch(() => []),
		listPayoutAccounts().catch(() => []),
	])
	const account = params.account ? `&account=${params.account}` : ""

	if (mailboxes.length === 0) {
		redirect(
			`/email/connect${account ? `?${account.slice(1)}` : ""}`,
		)
	}

	const mailbox = mailboxes.find(
		(entry) => entry.id === params.mailbox,
	)
	if (
		mailbox &&
		mailbox.method === "Forwarding" &&
		mailbox.state === "Pending"
	) {
		redirect(`/email/connect?mailbox=${mailbox.id}${account}`)
	}

	const linked = mailbox
		? BANK_CATALOG.filter((bank) =>
				sources.some(
					(source) =>
						source.connectedMailboxId === mailbox.id &&
						source.senderPattern === bank.senderPattern,
				),
			).map((bank) => bank.id)
		: []

	return (
		<>
			<PageHeader
				title={mailbox ? t("bankTitle") : t("emailTitle")}
				subtitle={
					mailbox
						? t("bankSubtitle", {
								address: mailbox.address,
							})
						: t("emailSubtitle")
				}
				aside={
					<ButtonLink
						href="/banks"
						variant="ghost"
						size="sm"
					>
						✕ {t("close")}
					</ButtonLink>
				}
			/>
			<PageBody>
				<section className="section-shell">
					{mailbox ? (
						<StepBanks
							catalog={BANK_CATALOG}
							mailboxId={mailbox.id}
							linked={linked}
							account={params.account}
							suggested={suggestCatalogBank(
								accounts.find(
									(entry) =>
										entry.id === params.account,
								),
							)}
						/>
					) : (
						<div className="flex flex-col gap-2 p-4 sm:p-6">
							{mailboxes.map((entry) => (
								<Link
									key={entry.id}
									href={`/banks/add?mailbox=${entry.id}${account}`}
									className="press flex items-center justify-between rounded-tile border-2 border-ink bg-paper-50 p-3 text-sm font-bold no-underline hover:bg-honey"
								>
									<span className="truncate">
										{entry.address}
									</span>
									<span aria-hidden="true">→</span>
								</Link>
							))}
							<ButtonLink
								href={`/email/connect${account ? `?${account.slice(1)}` : ""}`}
								variant="outline"
								className="mt-2 w-fit"
							>
								+ {t("newEmail")}
							</ButtonLink>
						</div>
					)}
				</section>
			</PageBody>
		</>
	)
}
