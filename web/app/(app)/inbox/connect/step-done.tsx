import { getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"
import type { ConnectedMailbox } from "@/lib/api/types"

/**
 * The email is connected. Accounts are linked to it next, each from its own
 * page — straight back to the one this flow started from, when it did.
 */
export async function StepDone({
	mailbox,
	account,
}: {
	mailbox: ConnectedMailbox
	/** The account whose detection sent the owner here. */
	account?: string
}) {
	const t = await getTranslations("connect.done")

	return (
		<div className="flex flex-col items-center gap-4 py-2 text-center">
			<span className="anim-pop flex h-16 w-16 items-center justify-center rounded-full border-2 border-ink bg-moss text-display-sm text-ink">
				✓
			</span>
			<p className="max-w-[46ch] text-body font-bold">
				{t("message", { address: mailbox.address })}
			</p>
			<p className="max-w-[46ch] text-meta text-ink-700">
				{t("firstNotification")}
			</p>
			<div className="flex flex-wrap justify-center gap-2">
				<ButtonLink
					href={
						account
							? `/payout-methods/${account}`
							: "/payout-methods"
					}
				>
					{t(account ? "backToAccount" : "linkAccounts")} →
				</ButtonLink>
				<ButtonLink
					href={`/inbox/${mailbox.id}`}
					variant="outline"
				>
					{t("openInbox")}
				</ButtonLink>
			</div>
		</div>
	)
}
