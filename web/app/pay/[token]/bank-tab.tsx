import { getFormatter, getTranslations } from "next-intl/server"

import { MethodTracker } from "@/app/pay/[token]/method-tracker"
import { BankRows } from "@/components/payee/bank-rows"
import { CopyRow } from "@/components/payee/copy-row"
import { DetailList } from "@/components/payee/detail-row"
import { MethodPanel } from "@/components/payee/method-panel"
import type { MethodTab } from "@/components/payee/method-tabs"
import type { PublicPayee, PublicPayment } from "@/lib/api/public"
import { formatMoney, formatPlainAmount } from "@/lib/format"
import { renderEpcQrSvg } from "@/lib/pay/qr"

/**
 * The bank transfer: an EPC QR the payer's banking app reads, and the same
 * facts in text with the reference — the causale — they must not forget to
 * write. When the payload cannot be expressed (an amount outside what EPC
 * allows, a name and reference that overflow 331 bytes) the QR gives way to a
 * note, and the IBAN in text is what the payer actually needs.
 */
export async function bankTab({
	payment,
	payee,
	iban,
}: {
	payment: PublicPayment
	payee: PublicPayee
	/** The payee's IBAN, known to be there. */
	iban: string
}): Promise<MethodTab> {
	const t = await getTranslations("pay")
	const format = await getFormatter()
	const qr =
		payee.holderName &&
		(await renderEpcQrSvg({
			holderName: payee.holderName,
			iban,
			amount: payment.amount,
			reference: payment.token,
			bic: payee.bic,
		}))

	return {
		id: "bank",
		label: t("methodBank"),
		panel: (
			<MethodPanel
				qr={qr || null}
				caption={t("qrUnavailable")}
				hint={t("hintBank")}
				note={t("noteBank", {
					token: payment.token,
					name: payee.holderName ?? t("thePayee"),
				})}
			>
				<MethodTracker
					token={payment.token}
					method="SepaTransfer"
				>
					<DetailList>
						<BankRows
							holderName={payee.holderName}
							iban={iban}
							bic={payee.bic}
						/>
						<CopyRow
							label={t("amount")}
							value={formatPlainAmount(
								format,
								payment.amount,
							)}
							display={formatMoney(
								format,
								payment.amount,
								payment.currency,
							)}
							mono={false}
						/>
						<CopyRow
							label={t("causale")}
							value={payment.token}
							emphasis="token"
						/>
					</DetailList>
				</MethodTracker>
			</MethodPanel>
		),
	}
}
