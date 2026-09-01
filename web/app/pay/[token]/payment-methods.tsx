import { getTranslations } from "next-intl/server"

import { DetailRow, Qr } from "@/app/pay/[token]/method-parts"
import {
	MethodTabs,
	type MethodTab,
} from "@/app/pay/[token]/method-tabs"
import { MethodTracker } from "@/app/pay/[token]/method-tracker"
import { CopyButton } from "@/components/copy-button"
import { payPalLink, satispayLink } from "@/lib/pay/epc"
import { renderEpcQrSvg, renderLinkQrSvg } from "@/lib/pay/qr"
import type { PublicPayment } from "@/lib/api/public"

/**
 * The ways this payer can settle.
 *
 * Every QR is rendered here on the server as inline SVG, so no QR library
 * reaches the browser and there is no second request while the image loads.
 * When a payload cannot be expressed — an amount outside what EPC allows, or a
 * name and reference that together overflow 331 bytes — the panel falls back to
 * the IBAN in text, which is what the payer actually needs.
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
			<p className="mx-6 mb-6 mt-4 rounded-[14px] border-2 border-ink bg-honey px-3 py-2.5 text-center text-xs">
				{t("noMethods")}
			</p>
		)
	}

	const copy = {
		label: common("copy"),
		copied: common("copied"),
	}

	const tabs: MethodTab[] = []

	if (payee.iban) {
		const qr =
			payee.holderName &&
			(await renderEpcQrSvg({
				holderName: payee.holderName,
				iban: payee.iban,
				amount: payment.amount,
				reference: payment.token,
				bic: payee.bic,
			}))

		tabs.push({
			id: "bank",
			label: t("methodBank"),
			panel: (
				<div className="flex flex-col items-center gap-3.5 px-6 pb-7 pt-5">
					<Qr
						svg={qr || null}
						caption={t("qrUnavailable")}
					/>

					<dl className="flex w-full flex-col gap-2">
						<DetailRow
							label={t("iban")}
							mono
							value={
								<span className="font-bold">
									{payee.iban}
								</span>
							}
							action={
								<CopyButton
									value={payee.iban}
									label={copy.label}
									copiedLabel={copy.copied}
									size="xs"
								/>
							}
						/>

						{payee.holderName ? (
							<DetailRow
								label={t("holder")}
								value={
									<span className="font-bold">
										{payee.holderName}
									</span>
								}
							/>
						) : null}

						<DetailRow
							label={t("causale")}
							mono
							value={
								<span className="font-extrabold text-ember">
									{payment.token}
								</span>
							}
							action={
								<CopyButton
									value={payment.token}
									label={copy.label}
									copiedLabel={copy.copied}
									size="xs"
								/>
							}
						/>
					</dl>

					<p className="text-center text-[11px] text-ink-600">
						{t("causaleWarning")}
					</p>

					<MethodTracker
						token={payment.token}
						method="SepaTransfer"
					/>
				</div>
			),
		})
	}

	if (payee.payPalHandle) {
		tabs.push(
			await handleTab({
				id: "paypal",
				label: "PayPal",
				handle: payee.payPalHandle,
				href: payPalLink(payee.payPalHandle, payment.amount),
				method: "PayPal",
				payment,
				copy,
			}),
		)
	}

	if (payee.satispayHandle) {
		tabs.push(
			await handleTab({
				id: "satispay",
				label: "Satispay",
				handle: payee.satispayHandle,
				href: satispayLink(payee.satispayHandle),
				method: "Satispay",
				payment,
				copy,
			}),
		)
	}

	return <MethodTabs tabs={tabs} />
}

/** PayPal and Satispay differ only in their label and link. */
async function handleTab({
	id,
	label,
	handle,
	href,
	method,
	payment,
	copy,
}: {
	id: string
	label: string
	handle: string
	href: string
	method: "PayPal" | "Satispay"
	payment: PublicPayment
	copy: { label: string; copied: string }
}): Promise<MethodTab> {
	const t = await getTranslations("pay")
	const qr = await renderLinkQrSvg(href)

	return {
		id,
		label,
		panel: (
			<div className="flex flex-col items-center gap-3.5 px-6 pb-7 pt-5">
				<Qr svg={qr} caption={t("qrUnavailable")} />

				<dl className="flex w-full flex-col gap-2">
					<DetailRow
						label={t("handle")}
						mono
						value={
							<span className="font-bold">
								{handle}
							</span>
						}
						action={
							<CopyButton
								value={handle}
								label={copy.label}
								copiedLabel={copy.copied}
								size="xs"
							/>
						}
					/>

					<DetailRow
						label={t("noteRef")}
						mono
						value={
							<span className="font-extrabold text-ember">
								{payment.token}
							</span>
						}
						action={
							<CopyButton
								value={payment.token}
								label={copy.label}
								copiedLabel={copy.copied}
								size="xs"
							/>
						}
					/>
				</dl>

				<MethodTracker
					token={payment.token}
					method={method}
					href={href}
					label={`${t("open")} ${label} →`}
				/>

				<p className="text-center text-[11px] text-ink-600">
					{t("pasteToken")}
				</p>
			</div>
		),
	}
}
