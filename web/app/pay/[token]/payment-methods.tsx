import { getFormatter, getTranslations } from "next-intl/server"

import { DetailRow, Qr } from "@/app/pay/[token]/method-parts"
import { formatIban } from "@/lib/banks/from-iban"
import {
	MethodTabs,
	type MethodTab,
} from "@/app/pay/[token]/method-tabs"
import { MethodTracker } from "@/app/pay/[token]/method-tracker"
import { CopyButton } from "@/components/copy-button"
import {
	payPalLink,
	revolutLink,
	satispayLink,
} from "@/lib/pay/links"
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
			<p className="mx-6 mb-6 mt-4 rounded-tile border-2 border-ink bg-honey px-3 py-2.5 text-center text-xs">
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
				<div className="flex flex-col items-center gap-4 px-5 pb-6 pt-5">
					<Qr
						svg={qr || null}
						caption={t("qrUnavailable")}
					/>

					<MethodTracker
						token={payment.token}
						method="SepaTransfer"
					>
						<dl className="flex w-full flex-col divide-y divide-paper-300">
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
								label={t("iban")}
								mono
								stacked
								value={
									<span className="font-bold">
										{formatIban(payee.iban)}
									</span>
								}
								action={
									<CopyButton
										value={payee.iban}
										label={copy.label}
										copiedLabel={copy.copied}
										accessibleLabel={t(
											"copyField",
											{
												field: t("iban"),
											},
										)}
										size="xs"
										className="touch-target"
									/>
								}
							/>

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
										accessibleLabel={t(
											"copyField",
											{
												field: t("causale"),
											},
										)}
										size="xs"
										className="touch-target"
									/>
								}
							/>
						</dl>

						<p className="text-center text-xs text-ink-600">
							{t("causaleWarning")}
						</p>
					</MethodTracker>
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
				href: payPalLink(
					payee.payPalHandle,
					payment.amount,
					payment.currency,
				),
				method: "PayPal",
				amountInLink: true,
				payment,
				copy,
			}),
		)
	}

	if (payee.revolutHandle) {
		tabs.push(
			await handleTab({
				id: "revolut",
				label: "Revolut",
				handle: payee.revolutHandle,
				href: revolutLink(payee.revolutHandle),
				method: "Revolut",
				amountInLink: false,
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
				amountInLink: false,
				payment,
				copy,
			}),
		)
	}

	return <MethodTabs tabs={tabs} />
}

/**
 * The link-based methods differ only in their label, their link, and whether
 * that link carries the amount. When it does not, the amount is shown with a
 * copy button right above the button, so the payer types nothing from memory.
 */
async function handleTab({
	id,
	label,
	handle,
	href,
	method,
	amountInLink,
	payment,
	copy,
}: {
	id: string
	label: string
	handle: string
	href: string
	method: "PayPal" | "Satispay" | "Revolut"
	amountInLink: boolean
	payment: PublicPayment
	copy: { label: string; copied: string }
}): Promise<MethodTab> {
	const t = await getTranslations("pay")
	const format = await getFormatter()
	const qr = await renderLinkQrSvg(href)
	const amount = payment.amount.toFixed(2)

	return {
		id,
		label,
		panel: (
			<div className="flex flex-col items-center gap-4 px-5 pb-6 pt-5">
				<Qr svg={qr} caption={t("qrUnavailable")} />

				<dl className="flex w-full flex-col divide-y divide-paper-300">
					{amountInLink ? null : (
						<DetailRow
							label={t("amountToEnter")}
							mono
							value={
								<span className="font-extrabold">
									{format.number(payment.amount, {
										style: "currency",
										currency: payment.currency,
									})}
								</span>
							}
							action={
								<CopyButton
									value={amount}
									label={copy.label}
									copiedLabel={copy.copied}
									accessibleLabel={t("copyField", {
										field: t("amountToEnter"),
									})}
									size="xs"
									className="touch-target"
								/>
							}
						/>
					)}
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
								accessibleLabel={t("copyField", {
									field: t("handle"),
								})}
								size="xs"
								className="touch-target"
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
								accessibleLabel={t("copyField", {
									field: t("noteRef"),
								})}
								size="xs"
								className="touch-target"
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

				<p className="text-center text-xs text-ink-600">
					{t("pasteToken")}
				</p>
			</div>
		),
	}
}
