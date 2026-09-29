/**
 * Identifies the bank from the IBAN itself, instead of asking the user to find
 * it in a list.
 *
 * An IBAN already names its institution: Italy carries a five-digit ABI code
 * at positions 5–10, Germany an eight-digit BLZ, and so on. So the search box
 * that used to sit above the form was solving a problem the input below it had
 * already solved — the user types the IBAN they were going to type anyway, and
 * the bank appears.
 *
 * The lookup degrades on purpose. An unknown code is not an error: it returns
 * null, the name field stays editable and empty, and everything still works.
 * That matters because the table below is a seed, not a register — it covers
 * the institutions most Italian users will have and nothing more. Growing it,
 * or moving it behind an API that resolves any IBAN, changes this file only.
 */

import ABI_REGISTER from "@/lib/banks/abi.json"

export type IbanBank = {
	/** National institution code, as it appears inside the IBAN. */
	code: string
	name: string
	/**
	 * Domain the bank sends notifications from, when known. This is what lets
	 * the reconciliation filter be pre-filled from the IBAN rather than picked
	 * from a second list.
	 */
	senderPattern?: string
}

/**
 * Italian ABI codes. Deliberately short: a wrong entry here shows a wrong bank
 * name on a field the user can correct, whereas a missing entry shows nothing
 * and costs them one line of typing. The second failure is the safer one, so
 * the list only carries codes worth being confident about.
 */
const ITALIAN_ABI: Record<string, IbanBank> = {
	"03069": {
		code: "03069",
		name: "Intesa Sanpaolo",
		senderPattern: "@intesasanpaolo.com",
	},
	"02008": {
		code: "02008",
		name: "UniCredit",
		senderPattern: "@unicredit.it",
	},
	"03015": {
		code: "03015",
		name: "FinecoBank",
		senderPattern: "@finecobank.com",
	},
	"07601": {
		code: "07601",
		name: "Poste Italiane — BancoPosta",
		senderPattern: "@poste.it",
	},
	"05034": { code: "05034", name: "Banco BPM" },
	"01005": { code: "01005", name: "BNL — BNP Paribas" },
	"03268": { code: "03268", name: "Banca Sella" },
}

/** Strips the formatting people paste or type by hand. */
export function normalizeIban(value: string): string {
	return value.replace(/[\s-]/g, "").toUpperCase()
}

/**
 * Shape check only. Enough to decide whether the institution code is worth
 * reading; whether the IBAN is actually right is `isValidIban`.
 */
export function looksLikeIban(value: string): boolean {
	return /^[A-Z]{2}\d{2}[A-Z0-9]{11,30}$/.test(normalizeIban(value))
}

/**
 * ISO 13616 mod-97 — the same check the API applies to a payout account, run
 * here so a mistyped digit is caught while the field still has focus rather
 * than after a round trip. Computed digit by digit, so no bigint and no
 * intermediate string of expanded letters.
 */
export function isValidIban(value: string): boolean {
	const iban = normalizeIban(value)
	if (!looksLikeIban(iban)) {
		return false
	}

	let remainder = 0
	for (let index = 0; index < iban.length; index++) {
		const code = iban.charCodeAt((index + 4) % iban.length)
		remainder =
			code >= 65
				? (remainder * 100 + (code - 55)) % 97
				: (remainder * 10 + (code - 48)) % 97
	}

	return remainder === 1
}

/**
 * The national institution code, or null when the country is one this does not
 * know how to read.
 */
export function institutionCode(value: string): string | null {
	const iban = normalizeIban(value)

	if (!looksLikeIban(iban)) {
		return null
	}

	// IT: IT kk C AAAAA BBBBB ccccccccccc — check digits, CIN, ABI, CAB.
	if (iban.startsWith("IT") && iban.length >= 10) {
		return iban.slice(5, 10)
	}

	return null
}

/**
 * The curated entries win: they carry the notification sender, and their names
 * are the ones people recognise ("Poste Italiane — BancoPosta" rather than the
 * registry's legal name). The ABI register behind them only supplies a name.
 */
export function bankFromIban(value: string): IbanBank | null {
	const code = institutionCode(value)
	if (!code) {
		return null
	}

	const curated = ITALIAN_ABI[code]
	if (curated) {
		return curated
	}

	const name = (ABI_REGISTER as Record<string, string>)[code]
	return name ? { code, name } : null
}

/**
 * Groups an IBAN in fours for display. Reading a 27-character string back to
 * check it against a bank statement is the one thing a payer actually does
 * with it, and unbroken it is close to impossible.
 */
export function formatIban(value: string): string {
	return normalizeIban(value)
		.replace(/(.{4})/g, "$1 ")
		.trim()
}
