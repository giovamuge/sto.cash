import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { StatusDot, type StatusTone } from "@/components/ui/badge"
import type { PayoutAccount } from "@/lib/api/payouts"
import { formatIban } from "@/lib/banks/iban"
import type { BankStatus } from "@/lib/mailboxes/bank-status"
import { displayKindOf, handleOf } from "@/lib/payouts/method"

/**
 * Whether payments into the account are noticed on their own: null when
 * nothing watches it, otherwise where its bank's mail stands.
 */
export type DetectionSummary = BankStatus | null

/** The card's colour is its type's, as in the design. */
const FILL = {
	iban: "bg-moss",
	paypal: "bg-violet",
	satispay: "bg-tangerine",
	revolut: "bg-honey",
} as const

const TONE: Record<BankStatus, StatusTone> = {
	receiving: "paid",
	waiting: "pending",
	setup: "pending",
	disconnected: "closed",
}

/** "IT60 X054 •••• 3456": enough to tell accounts apart, not to be copied. */
function maskIban(iban: string) {
	const [first, second] = formatIban(iban).split(" ")
	return `${first} ${second} •••• ${iban.replace(/\s/g, "").slice(-4)}`
}

/**
 * One account as a coloured tile that opens its page. Editing, making it the
 * default and removing it live on that page (AccountManager), where there is
 * room for the form. The fill is the type's own; the text stays ink on every
 * one of them.
 */
export async function AccountCard({
	account,
	detection,
}: {
	account: PayoutAccount
	detection: DetectionSummary
}) {
	const t = await getTranslations("payoutMethods")
	const common = await getTranslations("common")
	const kind = displayKindOf(account)
	const number = account.iban
		? maskIban(account.iban)
		: (handleOf(account) ?? "")

	return (
		<Link
			href={`/payout-methods/${account.id}`}
			aria-label={common("named", {
				label: t(`kind.${kind}`),
				name: account.displayName,
			})}
			className={`tile-card flex min-h-37.5 w-full flex-col justify-between gap-3 rounded-card px-4 py-3.5 ${FILL[kind]}`}
		>
			<div className="flex items-start justify-between gap-2">
				<span className="min-w-0 break-words text-title font-bold">
					{account.displayName}
				</span>
				<span className="shrink-0 text-meta font-bold">
					{t(`kind.${kind}`)}
				</span>
			</div>
			<div className="truncate font-mono text-body font-bold">
				{number}
			</div>
			<div className="flex items-center justify-between gap-2 text-meta font-bold">
				<span className="inline-flex items-center gap-1.5">
					<StatusDot
						tone={detection ? TONE[detection] : "closed"}
					/>
					{t(`detection.short.${detection ?? "off"}`)}
				</span>
				{account.isDefault ? (
					<span>★ {t("default")}</span>
				) : null}
			</div>
		</Link>
	)
}
