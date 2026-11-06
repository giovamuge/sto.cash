import { RowIcon } from "@/components/ui/section-parts"
import type { PayoutAccount } from "@/lib/api/payouts"
import { displayKindOf, handleOf } from "@/lib/payouts/method"
import type { PayoutMethodKind } from "@/lib/payouts/method"

const MARK: Record<
	PayoutMethodKind,
	{ glyph: string; tone: "moss" | "violet" | "tangerine" | "honey" }
> = {
	iban: { glyph: "IB", tone: "moss" },
	paypal: { glyph: "PP", tone: "violet" },
	satispay: { glyph: "S", tone: "tangerine" },
	revolut: { glyph: "R", tone: "honey" },
}

/**
 * The tile that says where money lands: the account's kind as two letters on
 * its colour, the way the design marks every request and every account.
 * Without an account it is a quiet grey tile.
 */
export function AccountTile({
	account,
	className,
}: {
	account?: PayoutAccount
	className?: string
}) {
	const mark = account ? MARK[displayKindOf(account)] : null
	return (
		<RowIcon tone={mark?.tone ?? "paper"} className={className}>
			<span className="text-2xs">{mark?.glyph ?? "—"}</span>
		</RowIcon>
	)
}

/** The number to show under an account's name: IBAN or handle. */
export function accountNumber(account: PayoutAccount): string {
	const iban = account.iban?.replace(/\s/g, "")
	if (iban && iban.length > 12) {
		return `${iban.slice(0, 4)} ${iban.slice(4, 8)} •••• ${iban.slice(-4)}`
	}
	return iban ?? handleOf(account) ?? ""
}
