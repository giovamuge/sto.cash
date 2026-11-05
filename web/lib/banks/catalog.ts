import type { FilterFormat } from "@/lib/api/types"
import CATALOG from "@/lib/banks/catalog.json"

/**
 * A curated starting point for onboarding a bank.
 *
 * The API already models everything needed to recognise a provider's mail —
 * sender pattern, content keywords, field labels, extraction templates. What
 * it cannot supply is *discoverability*: nobody should have to know which
 * domain their bank sends notifications from before they can use the product.
 *
 * So this is a catalog, not a source of truth. Picking an entry pre-fills the
 * create form and the user can change every field before submitting; the
 * record that gets created is an ordinary NotificationSource with no link back
 * here. That is deliberate — it means the catalog can be wrong, or out of
 * date, without corrupting anything, and it can grow without a schema change.
 *
 * When these entries need to be curated centrally rather than shipped with the
 * frontend — corrected once for every user instead of per install — this file
 * becomes a `banks` table behind `GET /banks` and the shape below is already
 * the payload.
 *
 * The patterns are the banks' public domains and are a *suggestion*: a
 * provider may well send notifications from a different subdomain, which is
 * why the form asks the user to check one real message before saving. Each is
 * a whole domain: sender matching is anchored to domain labels, so a truncated
 * "@paypal." matched nothing and every notification was forwarded, then
 * dropped (PayPal Italia writes from @paypal.it).
 *
 * The entries are catalog.json, shared with the phone: it embeds the same file
 * (BankCatalog.cs), so the console and the app cannot offer different banks.
 */
export type BankTemplate = {
	id: string
	/** Shown in the picker. */
	name: string
	/** ISO country, for grouping once the list grows. */
	country: string
	/** Substring matched against the From address. */
	senderPattern: string
	/**
	 * Narrows the sender match further, for providers whose mail is not all
	 * payment notifications. Empty means the sender alone is enough.
	 */
	contentKeywords: string[]
	/**
	 * Label preceding the amount in this provider's mail, when the built-in
	 * "Amount"/"Importo" pair does not cover it.
	 */
	amountLabel?: string
	ibanLabel?: string
	debtorLabel?: string
	/** Sensible default; the user can still pick another. */
	suggestedFilterFormat?: FilterFormat
}

export const BANK_CATALOG: readonly BankTemplate[] = CATALOG

export function findBank(id: string): BankTemplate | undefined {
	return BANK_CATALOG.find((bank) => bank.id === id)
}
