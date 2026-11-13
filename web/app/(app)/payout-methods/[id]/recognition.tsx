import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { disableDetectionAction } from "@/app/(app)/payout-methods/[id]/actions"
import { DetectionForm } from "@/app/(app)/payout-methods/[id]/detection-form"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { BankStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"
import type { PayoutAccount } from "@/lib/api/payouts"
import { BANK_CATALOG } from "@/lib/banks/catalog"
import { suggestCatalogBank } from "@/lib/banks/suggest"
import { bankStatus } from "@/lib/mailboxes/bank-status"
import { connectUrl } from "@/lib/mailboxes/connect-url"

/**
 * The design's "Riconoscimento automatico" block: what is watching this
 * account (one row, linking to the email it arrives on), or the way to start.
 * The owner meets detection here, on the account, never as a bank: the bank's
 * sender behind it is shared with any other account at that bank on the same
 * email, because its mail rarely says which of them the money reached.
 */
export async function Recognition({
	account,
	source,
	mailbox,
	mailboxes,
	sharedWith,
}: {
	account: PayoutAccount
	source?: NotificationSource
	mailbox?: ConnectedMailbox
	mailboxes: readonly ConnectedMailbox[]
	sharedWith: readonly string[]
}) {
	const t = await getTranslations("account.detection")
	const status = source ? bankStatus(source, mailbox) : null
	const sender = source
		? [source.senderPattern, ...source.contentKeywords].join(
				" + ",
			)
		: ""

	return (
		<div className="mt-2 border-t-2 border-ink pt-5.5">
			<h2 className="text-title font-bold">{t("title")}</h2>
			<p className="mt-0.5 max-w-[62ch] text-meta text-ink-600">
				{t("lead")}
			</p>

			{source && status ? (
				<>
					<Link
						href={
							mailbox
								? `/inbox/${mailbox.id}`
								: "/inbox"
						}
						className="-mx-1.5 mt-2 flex items-center gap-3 rounded-row border-t-1.5 border-paper-300 px-1.5 py-3 no-underline hover:bg-paper-150"
					>
						<span className="min-w-0 flex-1">
							<span className="block font-bold">
								{source.displayName}
							</span>
							<span className="block truncate font-mono text-meta text-ink-600">
								{sender}
							</span>
						</span>
						<BankStatusBadge
							status={status}
							label={t(`status.${status}`)}
						/>
						<span
							aria-hidden="true"
							className="font-bold text-paper-600"
						>
							›
						</span>
					</Link>
					<p className="text-meta text-ink-600">
						{t(`statusHint.${status}`)}
					</p>
					{sharedWith.length > 0 ? (
						<p className="mt-2 text-meta text-ink-600">
							{t("shared", {
								accounts: sharedWith.join(", "),
							})}
						</p>
					) : null}
					<div className="flex flex-wrap items-center gap-x-4.5 gap-y-2.5 pt-3.5">
						{status === "setup" && mailbox ? (
							<ButtonLink
								href={connectUrl({
									mailbox: mailbox.id,
									account: account.id,
								})}
								variant="outline"
								size="sm"
							>
								{t("finish")} →
							</ButtonLink>
						) : null}
						<ConfirmSubmit
							action={disableDetectionAction}
							fields={{ account: account.id }}
							label={t("disable")}
							confirm={t("disableConfirm")}
							keep={t("keep")}
							triggerClassName="px-0 text-ember"
						/>
					</div>
				</>
			) : (
				<>
					<p className="mt-2 border-t-1.5 border-paper-300 py-3 text-meta text-ink-600">
						{t("off")}
					</p>
					{mailboxes.length > 0 ? (
						<DetectionForm
							accountId={account.id}
							mailboxes={mailboxes.map((entry) => ({
								id: entry.id,
								label: entry.address,
							}))}
							banks={BANK_CATALOG.map((bank) => ({
								id: bank.id,
								label: bank.name,
							}))}
							suggestedBank={suggestCatalogBank(
								account,
							)}
						/>
					) : (
						<ButtonLink
							href={connectUrl({ account: account.id })}
							variant="outline"
							size="sm"
						>
							{t("connectEmail")}
						</ButtonLink>
					)}
				</>
			)}
		</div>
	)
}
