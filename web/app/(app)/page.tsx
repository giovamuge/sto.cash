import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { AccountPreview } from "@/app/(app)/account-preview"
import { Ledger } from "@/app/(app)/payments/ledger"
import { PollStatus } from "@/components/poll-status"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { me } from "@/lib/api/auth"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayments } from "@/lib/api/payments"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { linkIndex } from "@/lib/mailboxes/links"

/** How many requests the front page shows before "See all". */
const RECENT = 5

/**
 * The front page, as on the app's Home: the accounts the money arrives in,
 * then the latest requests and the way to ask for a new one. Everything here
 * is a preview of a section that holds the whole list.
 */
export default async function HomePage() {
	const t = await getTranslations("home")

	// The layout already read these for the sidebar; `cache` makes them free.
	const [user, payments, accounts, sources, mailboxes] =
		await Promise.all([
			me(),
			listPayments(),
			listPayoutAccounts(),
			listNotificationSources().catch(() => []),
			listConnectedMailboxes().catch(() => []),
		])
	const links = linkIndex({ accounts, sources, mailboxes })
	const name = user.displayName?.trim()
	const open = payments.filter(
		(payment) => payment.status === "Pending",
	).length

	return (
		<>
			<PageHeader
				title={
					name
						? t("greeting", { name })
						: t("greetingPlain")
				}
				aside={
					<div className="flex flex-wrap items-center gap-3">
						<PollStatus />
						<ButtonLink href="/link" variant="outline">
							{t("actions.shareLink")}
						</ButtonLink>
						<ButtonLink href="/payments/new" size="lg">
							+ {t("actions.newRequest")}
						</ButtonLink>
					</div>
				}
			/>

			<PageBody>
				<AccountPreview
					accounts={accounts.map((account) => ({
						account,
						status: links.statusOf(account),
					}))}
				/>

				<Ledger
					payments={payments.slice(0, RECENT)}
					accounts={accounts}
					title={t("requests")}
					aside={
						<span className="flex items-center gap-3 font-medium">
							<span className="text-ink-600">
								{t("openCount", { count: open })}
							</span>
							{payments.length > 0 ? (
								<Link href="/payments">
									{t("seeAll")} →
								</Link>
							) : null}
						</span>
					}
				/>
			</PageBody>
		</>
	)
}
