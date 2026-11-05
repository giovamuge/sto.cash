import { getTranslations } from "next-intl/server"

import { CopyRow } from "@/components/payee/copy-row"
import { DetailRow } from "@/components/payee/detail-row"
import { formatIban } from "@/lib/banks/iban"

/**
 * The coordinates of a bank transfer: who it goes to and the IBAN, with the
 * IBAN stacked at full width — it must be read whole, and truncated it is the
 * one value on the page a payer cannot use. The BIC only when asked for: a
 * SEPA transfer inside the euro area does not need it.
 */
export async function BankRows({
	holderName,
	iban,
	bic,
	showBic = false,
}: {
	holderName: string | null
	iban: string
	bic: string | null
	showBic?: boolean
}) {
	const t = await getTranslations("pay")

	return (
		<>
			{holderName ? (
				<DetailRow
					label={t("holder")}
					value={
						<span className="font-bold">
							{holderName}
						</span>
					}
				/>
			) : null}

			<CopyRow
				label={t("iban")}
				value={iban}
				display={formatIban(iban)}
				stacked
			/>

			{showBic && bic ? (
				<DetailRow label={t("bic")} mono value={bic} />
			) : null}
		</>
	)
}
