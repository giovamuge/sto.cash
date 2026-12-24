import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { CopyButton } from "@/components/copy-button"
import {
	MailPart,
	MailPartTitle,
	underlineLink,
} from "@/components/mail/parts"
import { ConnectionStateBadge } from "@/components/ui/badge"
import type { ConnectedMailbox } from "@/lib/api/types"

/** The mailbox's own address, whether it is connected, and how to use it. */
export async function AddressPart({
	mailbox,
	rule,
}: {
	mailbox: ConnectedMailbox
	/** Whether a line separates it from what is above. */
	rule: boolean
}) {
	const t = await getTranslations("email")
	const common = await getTranslations("common")
	const tInbox = await getTranslations("inbox")

	return (
		<MailPart rule={rule}>
			<MailPartTitle
				aside={
					<ConnectionStateBadge
						state={mailbox.state}
						label={t(`state.${mailbox.state}`)}
					/>
				}
			>
				{t("addressTitle")}
			</MailPartTitle>
			{mailbox.ingestAddress ? (
				<div className="flex flex-col gap-3">
					<div className="flex flex-wrap items-center gap-x-4 gap-y-3">
						<code className="min-w-0 flex-1 basis-60 break-all font-mono text-display-xs font-bold tracking-title">
							{mailbox.ingestAddress}
						</code>
						<CopyButton
							value={mailbox.ingestAddress}
							label={tInbox("copyAddress")}
							copiedLabel={common("copied")}
							accessibleLabel={common("copyNamed", {
								name: mailbox.ingestAddress,
							})}
							variant="honey"
						/>
					</div>
					<p className="max-w-[64ch] text-meta text-ink-700">
						{tInbox("forwardNote")}
					</p>
					<div className="grid gap-x-7 gap-y-3.5 border-t-1.5 border-paper-300 pt-3.5 text-meta sm:grid-cols-2">
						<div>
							<p className="font-bold">
								{tInbox("forwardStep1Title")}
							</p>
							<p className="text-ink-600">
								{tInbox("forwardStep1")}
							</p>
						</div>
						<div>
							<p className="font-bold">
								{tInbox("forwardStep2Title")}
							</p>
							<p className="text-ink-600">
								{tInbox("forwardStep2")}{" "}
								<Link
									href="/payout-methods"
									className={underlineLink}
								>
									{tInbox("toAccounts")}
								</Link>
							</p>
						</div>
					</div>
				</div>
			) : (
				<p className="text-meta text-ink-700">
					{t("direct")}
				</p>
			)}
		</MailPart>
	)
}
