import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { ConnectionStateBadge } from "@/components/ui/badge"
import type { NotificationSource } from "@/lib/api/types"
import { bankFromIban } from "@/lib/banks/from-iban"

/**
 * Automatic reconciliation, shown inside the bank account it belongs to rather
 * than as a section of its own.
 *
 * Splitting them was the original mistake: "banks" listed email filters while
 * "payout accounts" listed IBANs, so the same bank appeared twice, in two
 * places, with no visible relationship — and it was on the user to know that
 * configuring one without the other left payments arriving but never matching.
 * Here the account states its own reconciliation status, and the sender domain
 * comes from the IBAN, so there is nothing left to connect by hand.
 */
export async function ReconciliationLink({
	iban,
	sources,
}: {
	iban: string
	sources: readonly NotificationSource[]
}) {
	const t = await getTranslations("payoutMethods")
	const bank = bankFromIban(iban)

	const source = bank?.senderPattern
		? sources.find((candidate) =>
				candidate.senderPattern
					.toLowerCase()
					.includes(bank.senderPattern!.toLowerCase()),
			)
		: undefined

	if (source) {
		return (
			<Link
				href={`/banks/${source.id}`}
				className="flex flex-wrap items-center gap-2 border-2 border-black bg-white px-3 py-2 text-xs hover:bg-golden-bell-100"
			>
				<span className="font-semibold">
					{t("reconciliation.title")}
				</span>
				<code className="font-token text-neutral-600">
					{source.senderPattern}
				</code>
				<span className="ml-auto">
					<ConnectionStateBadge
						state={source.state}
						label={t(
							`reconciliation.state.${source.state}`,
						)}
					/>
				</span>
			</Link>
		)
	}

	return (
		<div className="border-2 border-dashed border-black bg-white px-3 py-2 text-xs">
			<p className="font-semibold">
				{t("reconciliation.notConfigured")}
			</p>
			<p className="mt-1 text-neutral-600">
				{bank
					? t("reconciliation.prefilled", {
							bank: bank.name,
						})
					: t("reconciliation.manual")}
			</p>
			<Link
				href={
					bank?.senderPattern
						? `/banks?sender=${encodeURIComponent(bank.senderPattern)}&name=${encodeURIComponent(bank.name)}`
						: "/banks"
				}
				className="mt-2 inline-block font-semibold underline underline-offset-2"
			>
				{t("reconciliation.configure")} →
			</Link>
		</div>
	)
}
