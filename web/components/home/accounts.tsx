import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { AccountCard } from "@/app/(app)/payout-methods/account-card"
import { textActionClasses } from "@/components/ui/form-rows"
import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"
import { linkIndex } from "@/lib/mailboxes/links"

const SHOWN = 4

const tileClasses =
	"flex min-h-37.5 w-full flex-col items-center justify-center gap-1 rounded-card border-2 border-dashed border-ink bg-transparent px-4 py-3.5 text-center text-body font-bold no-underline hover:bg-paper-100"

/**
 * The owner's accounts as the coloured cards of the accounts page, the first
 * few of them, then a dashed card to add another.
 */
export async function Accounts({
	accounts,
	sources,
	mailboxes,
}: {
	accounts: readonly PayoutAccount[]
	sources: readonly NotificationSource[]
	mailboxes: readonly ConnectedMailbox[]
}) {
	const t = await getTranslations("home")
	const links = linkIndex({ accounts, sources, mailboxes })
	const hidden = accounts.length - SHOWN

	return (
		<section aria-labelledby="accounts-title">
			<div className="flex flex-wrap items-baseline justify-between gap-2.5 pb-3">
				<h2
					id="accounts-title"
					className="text-title font-bold"
				>
					{t("accountsTitle")}
				</h2>
				{accounts.length > 0 ? (
					<Link
						href="/payout-methods"
						className={textActionClasses}
					>
						{t("seeAll")} ›
					</Link>
				) : null}
			</div>
			<ul className="grid grid-cols-[repeat(auto-fill,minmax(260px,1fr))] gap-4.5">
				{accounts.slice(0, SHOWN).map((account) => (
					<li key={account.id} className="flex">
						<AccountCard
							account={account}
							detection={links.statusOf(account)}
						/>
					</li>
				))}
				{hidden > 0 ? (
					<li className="flex">
						<Link
							href="/payout-methods"
							className={tileClasses}
						>
							{t("accountsMore", { count: hidden })}
						</Link>
					</li>
				) : null}
				<li className="flex">
					<Link
						href="/payout-methods/new"
						className={tileClasses}
					>
						+ {t("addAccount")}
					</Link>
				</li>
			</ul>
		</section>
	)
}
