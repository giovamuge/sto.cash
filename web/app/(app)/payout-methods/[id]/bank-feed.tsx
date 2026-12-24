import { getFormatter, getTranslations } from "next-intl/server"

import { BankFeedForm } from "@/app/(app)/payout-methods/[id]/bank-feed-form"
import { disconnectBankAction } from "@/app/(app)/payout-methods/[id]/bank-actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import {
	listBankConnections,
	listBankInstitutions,
} from "@/lib/api/bank-connections"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { BankConnection } from "@/lib/api/types"
import type { BankOutcome } from "@/lib/banks/connect-outcome"
import { formatMoment } from "@/lib/format"

/** The connection reading this account: the one at its IBAN, connected first. */
function connectionOf(
	account: PayoutAccount,
	connections: readonly BankConnection[],
) {
	const iban = account.iban?.replace(/\s/g, "").toUpperCase()
	return connections.find((connection) => connection.iban === iban)
}

/**
 * "Movimenti del conto": the account's own transactions, read at the bank
 * with the owner's consent (PSD2, read-only), as the strongest evidence a
 * payment arrived. Only for an account with an IBAN, and only where this
 * installation has a bank feed; otherwise the block is not shown at all.
 */
export async function BankFeed({
	account,
	status,
}: {
	account: PayoutAccount
	status?: BankOutcome
}) {
	if (!account.iban) {
		return null
	}

	const t = await getTranslations("account.bankFeed")
	const format = await getFormatter()
	const country = account.iban.slice(0, 2).toUpperCase()
	const [connections, banks] = await Promise.all([
		listBankConnections().catch(() => []),
		listBankInstitutions(country).catch(() => null),
	])
	const connection = connectionOf(account, connections)
	if (!banks && !connection) {
		return null
	}

	return (
		<div className="mt-6 border-t-2 border-ink pt-5.5">
			<h2 className="text-title font-bold">{t("title")}</h2>
			<p className="mt-0.5 max-w-[62ch] text-meta text-ink-600">
				{t("lead")}
			</p>
			{status ? (
				<p role="status" className="mt-2 text-meta font-bold">
					{t(`outcome.${status}`)}
				</p>
			) : null}

			{connection?.connected ? (
				<div className="mt-2 border-t-1.5 border-paper-300 py-3">
					<p className="font-bold">
						{connection.institution}
					</p>
					<p className="text-meta text-ink-600">
						{t("validUntil", {
							date: formatMoment(
								format,
								connection.validUntil,
							),
						})}
						{" · "}
						{connection.lastSyncedAt
							? t("lastRead", {
									date: formatMoment(
										format,
										connection.lastSyncedAt,
									),
								})
							: t("notReadYet")}
					</p>
					<ConfirmSubmit
						action={disconnectBankAction}
						fields={{ connection: connection.id }}
						label={t("disconnect")}
						confirm={t("disconnectConfirm")}
						keep={t("keep")}
						triggerClassName="mt-2 px-0 text-ember"
					/>
				</div>
			) : (
				<>
					<p className="mt-2 border-t-1.5 border-paper-300 py-3 text-meta text-ink-600">
						{connection?.disconnectReason
							? t(
									`ended.${connection.disconnectReason}`,
								)
							: t("off")}
					</p>
					{banks ? (
						<BankFeedForm
							accountId={account.id}
							country={country}
							banks={banks.map((bank) => bank.name)}
						/>
					) : null}
				</>
			)}
		</div>
	)
}
