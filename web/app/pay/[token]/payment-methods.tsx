import { getTranslations } from "next-intl/server"

import { MethodTracker } from "@/app/pay/[token]/method-tracker"
import { CopyButton } from "@/components/copy-button"
import { payPalLink, satispayLink } from "@/lib/pay/epc"
import { renderEpcQrSvg } from "@/lib/pay/qr"
import type { PublicPayment } from "@/lib/api/public"

/**
 * The ways this payer can settle, in the order most people will want them.
 *
 * The QR is rendered here on the server as inline SVG, so no QR library
 * reaches the browser and there is no second request while the image loads.
 * When the payload cannot be expressed — an amount outside what EPC allows,
 * or a name and reference that together overflow 331 bytes — the block simply
 * falls back to the IBAN in text, which is what the payer actually needs.
 */
export async function PaymentMethods({
	payment,
}: {
	payment: PublicPayment
}) {
	const t = await getTranslations("pay")
	const common = await getTranslations("common")
	const payee = payment.payee

	if (!payee) {
		return (
			<p className="border-2 border-black bg-golden-bell-100 p-3 text-sm">
				{t("noMethods")}
			</p>
		)
	}

	const qr =
		payee.iban && payee.holderName
			? await renderEpcQrSvg({
					holderName: payee.holderName,
					iban: payee.iban,
					amount: payment.amount,
					reference: payment.token,
					bic: payee.bic,
				})
			: null

	return (
		<div className="space-y-4 border-t-2 border-black pt-5 text-left">
			<h2 className="text-center text-sm font-bold">
				{t("payWith")}
			</h2>

			{payee.iban ? (
				<section className="space-y-3 border-2 border-black bg-white p-4">
					{qr ? (
						<>
							<p className="text-center text-xs font-semibold">
								{t("scanQr")}
							</p>
							{/* Inline SVG from our own server; nothing here is
							    user-authored markup. */}
							<div
								className="mx-auto w-fit"
								dangerouslySetInnerHTML={{
									__html: qr,
								}}
							/>
						</>
					) : (
						<p className="text-center text-xs text-neutral-600">
							{t("qrUnavailable")}
						</p>
					)}

					<dl className="space-y-1 text-xs">
						<div>
							<dt className="font-semibold">
								{t("iban")}
							</dt>
							<dd className="font-token break-all">
								{payee.iban}
							</dd>
						</div>
						{payee.holderName ? (
							<div>
								<dt className="font-semibold">
									{t("holder")}
								</dt>
								<dd>{payee.holderName}</dd>
							</div>
						) : null}
					</dl>

					<CopyButton
						value={payee.iban}
						label={common("copy")}
						copiedLabel={common("copied")}
					/>
					<MethodTracker
						token={payment.token}
						method="SepaTransfer"
					/>
				</section>
			) : null}

			{payee.payPalHandle || payee.satispayHandle ? (
				<section className="space-y-2">
					{payee.payPalHandle ? (
						<MethodTracker
							token={payment.token}
							method="PayPal"
							href={payPalLink(
								payee.payPalHandle,
								payment.amount,
							)}
							label={t("openPayPal")}
						/>
					) : null}
					{payee.satispayHandle ? (
						<MethodTracker
							token={payment.token}
							method="Satispay"
							href={satispayLink(payee.satispayHandle)}
							label={t("openSatispay")}
						/>
					) : null}
					<p className="text-xs text-neutral-600">
						{t("pasteToken")}
					</p>
				</section>
			) : null}
		</div>
	)
}
