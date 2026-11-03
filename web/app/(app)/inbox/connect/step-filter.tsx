import { getTranslations } from "next-intl/server"

import { ProbeForm } from "@/app/(app)/inbox/connect/probe-form"
import { CopyButton } from "@/components/copy-button"
import { ButtonLink } from "@/components/ui/button"
import { listNotificationSources } from "@/lib/api/notification-sources"
import type { ConnectedMailbox } from "@/lib/api/types"

/**
 * The owner writes the rule in their own mail, by hand: forward to this
 * email's sto.cash address only the payment notifications, never to spam.
 * Then the test goes out, built to pass the rule they describe here.
 *
 * A generated Gmail filter is still offered, as an option, once there are
 * banks on the email to put in it; importing it is not required.
 */
export async function StepFilter({
	mailbox,
	account,
}: {
	mailbox: ConnectedMailbox
	account?: string
}) {
	const t = await getTranslations("connect.filter")
	const common = await getTranslations("common")
	const senders = (await listNotificationSources().catch(() => []))
		.filter((source) => source.connectedMailboxId === mailbox.id)
		.map((source) => source.senderPattern)

	return (
		<div className="flex flex-col gap-5 p-4 sm:p-6">
			<ol className="flex list-decimal flex-col gap-3 pl-5 text-sm">
				<li>{t("manual.create")}</li>
				<li>
					{t("manual.forward")}
					<div className="mt-2 flex flex-wrap items-center gap-2 rounded-tile border-2 border-ink bg-paper-200 p-2.5">
						<code className="min-w-0 flex-1 break-all font-mono text-body font-bold">
							{mailbox.ingestAddress}
						</code>
						<CopyButton
							value={mailbox.ingestAddress ?? ""}
							label={common("copy")}
							copiedLabel={common("copied")}
							size="xs"
						/>
					</div>
				</li>
				<li>
					{t("manual.match")}
					{senders.length > 0 ? (
						<span className="mt-1 block text-xs text-ink-700">
							{t("manual.senders", {
								senders: senders.join(", "),
							})}
						</span>
					) : null}
				</li>
				<li>{t("manual.spam")}</li>
			</ol>

			<p className="rounded-xl bg-paper-200 px-3 py-2 text-xs text-ink-700">
				🔒 {t("privacy")}
			</p>

			<ProbeForm
				mailboxId={mailbox.id}
				account={account}
				keywords={mailbox.probeKeywords}
			/>

			{mailbox.provider === "Gmail" && senders.length > 0 ? (
				<p className="flex flex-wrap items-center gap-2 border-t-2 border-dashed border-paper-400 pt-4 text-xs text-ink-700">
					{t("optionalDownload")}
					<ButtonLink
						href={`/inbox/${mailbox.id}/filter`}
						download
						variant="ghost"
						size="xs"
					>
						↓ {t("gmail.downloadButton")}
					</ButtonLink>
				</p>
			) : null}
		</div>
	)
}
