import { redirect } from "next/navigation"

/**
 * Banks used to have pages of their own. They are now part of the account
 * they report on, so links already sent land on the accounts.
 */
export default function LegacyBanksPage() {
	redirect("/payout-methods")
}
