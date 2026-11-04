import { useEffect, useState } from "react"

import type { IbanBank } from "@/lib/banks/from-iban"

/**
 * The bank behind an IBAN, for a form that shows it as the IBAN is typed.
 *
 * The register is loaded the first time there is a valid IBAN to look up, not
 * with the page: most visits to the form never type one, and the register is
 * the heaviest thing in it. Null while it loads, for an unknown bank, and
 * whenever `iban` is null.
 */
export function useIbanBank(iban: string | null): IbanBank | null {
	const [found, setFound] = useState<{
		iban: string
		bank: IbanBank | null
	} | null>(null)

	useEffect(() => {
		if (iban === null) {
			return
		}

		let current = true
		void import("@/lib/banks/from-iban").then(
			({ bankFromIban }) => {
				if (current) {
					setFound({ iban, bank: bankFromIban(iban) })
				}
			},
		)

		return () => {
			current = false
		}
	}, [iban])

	return found !== null && found.iban === iban ? found.bank : null
}
