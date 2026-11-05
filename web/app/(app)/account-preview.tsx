import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { BankStatusBadge, StatusLabel } from "@/components/ui/badge"
import { MethodIcon } from "@/components/ui/method-icon"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { BankStatus } from "@/lib/mailboxes/bank-status"
import { displayKindOf } from "@/lib/payouts/method"

/**
 * The accounts at a glance, as the app's Home shows them: one tile each,
 * saying whether payments into it are read on their own, and opening the
 * account's page. Editing stays on that page; this is a preview.
 */
export async function AccountPreview({
	accounts,
}: {
	accounts: readonly {
		account: PayoutAccount
		status: BankStatus | null
	}[]
}) {
	const t = await getTranslations("home")
	const detection = await getTranslations(
		"payoutMethods.detection.short",
	)

	return (
		<ul className="grid grid-cols-1 gap-3 sm:grid-cols-2 xl:grid-cols-3">
			{accounts.map(({ account, status }) => (
				<li key={account.id}>
					<Link
						href={`/payout-methods/${account.id}`}
						className="press flex h-full items-center gap-3 rounded-card border-2 border-ink bg-paper-50 p-4 no-underline hover:bg-paper-100"
					>
						<MethodIcon kind={displayKindOf(account)} />
						<span className="min-w-0 flex-1">
							<span className="block truncate text-lead font-bold">
								{account.displayName}
								{account.isDefault ? " ★" : null}
							</span>
						</span>
						{status ? (
							<BankStatusBadge
								status={status}
								label={detection(status)}
							/>
						) : (
							<StatusLabel tone="closed">
								{detection("off")}
							</StatusLabel>
						)}
					</Link>
				</li>
			))}
			<li>
				<Link
					href="/payout-methods"
					className="press flex h-full flex-col justify-center rounded-card border-2 border-dashed border-ink-600 p-4 no-underline hover:bg-paper-50"
				>
					<span className="text-lead font-bold">
						+ {t("addCard")}
					</span>
					<span className="text-meta text-ink-600">
						{t("addCardHint")}
					</span>
				</Link>
			</li>
		</ul>
	)
}
