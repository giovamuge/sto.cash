import type { PayoutAccount } from "@/lib/api/payouts"
import { BANK_CATALOG } from "@/lib/banks/catalog"
import { bankFromIban } from "@/lib/banks/from-iban"
import { primaryMethodOf } from "@/lib/payouts/method"

/**
 * The catalog entry whose mail reports on this account, when it can be told:
 * from the IBAN's bank for a transfer account, from the service itself for a
 * handle. Used to pre-select the bank so the common case is one confirmation.
 */
export function suggestCatalogBank(
	account: PayoutAccount | undefined,
) {
	if (!account) {
		return undefined
	}

	const kind = primaryMethodOf(account)
	if (kind && kind !== "iban") {
		return BANK_CATALOG.find((bank) => bank.id === kind)?.id
	}

	const sender = account.iban
		? bankFromIban(account.iban)?.senderPattern
		: undefined
	return sender
		? BANK_CATALOG.find((bank) => bank.senderPattern === sender)
				?.id
		: undefined
}
