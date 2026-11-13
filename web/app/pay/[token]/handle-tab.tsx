import { getFormatter, getTranslations } from "next-intl/server"

import { MethodTracker } from "@/app/pay/[token]/method-tracker"
import { CopyRow } from "@/components/payee/copy-row"
import { DetailList } from "@/components/payee/detail-row"
import { MethodPanel } from "@/components/payee/method-panel"
import type { MethodTab } from "@/components/payee/method-tabs"
import type { PublicPayment } from "@/lib/api/public"
import { formatMoney, formatPlainAmount } from "@/lib/format"
import { renderLinkQrSvg } from "@/lib/pay/qr"

/**
 * The link-based methods differ only in their label, their link, and whether
 * that link carries the amount. When it does not, the amount is shown with a
 * copy button right above the button, so the payer types nothing from memory.
 */
export async function handleTab({
	id,
	label,
	handle,
	href,
	method,
	amountInLink,
	payment,
}: {
	id: string
	label: string
	handle: string
	href: string
	method: "PayPal" | "Satispay" | "Revolut"
	amountInLink: boolean
	payment: PublicPayment
}): Promise<MethodTab> {
	const t = await getTranslations("pay")
	const format = await getFormatter()
	const qr = await renderLinkQrSvg(href)

	return {
		id,
		label,
		panel: (
			<MethodPanel
				qr={qr}
				caption={t("qrUnavailable")}
				hint={
					amountInLink ? t("hintLinkAmount") : t("hintLink")
				}
				note={t("pasteToken", { token: payment.token })}
			>
				<DetailList>
					{amountInLink ? null : (
						<CopyRow
							label={t("amountToEnter")}
							value={formatPlainAmount(
								format,
								payment.amount,
							)}
							display={formatMoney(
								format,
								payment.amount,
								payment.currency,
							)}
							emphasis="strong"
						/>
					)}
					<CopyRow label={t("handle")} value={handle} />
					<CopyRow
						label={t("noteRef")}
						value={payment.token}
						emphasis="token"
					/>
				</DetailList>

				<MethodTracker
					token={payment.token}
					method={method}
					href={href}
					label={`${t("open")} ${label} ↗`}
				/>
			</MethodPanel>
		),
	}
}
