import { getTranslations } from "next-intl/server"

import { DetailRow, Qr } from "@/app/pay/[token]/method-parts"
import {
	MethodTabs,
	type MethodTab,
} from "@/app/pay/[token]/method-tabs"
import { CopyButton } from "@/components/copy-button"
import { ButtonLink } from "@/components/ui/button"
import type { PublicPayee } from "@/lib/api/public"
import { bankFromIban } from "@/lib/banks/from-iban"
import { formatIban } from "@/lib/banks/iban"
import { handleLink, type HandleMethod } from "@/lib/pay/links"
import { renderEpcQrSvg, renderLinkQrSvg } from "@/lib/pay/qr"

const HANDLES: readonly {
	key: keyof PublicPayee
	method: HandleMethod
	label: string
}[] = [
	{ key: "payPalHandle", method: "paypal", label: "PayPal" },
	{ key: "revolutHandle", method: "revolut", label: "Revolut" },
	{ key: "satispayHandle", method: "satispay", label: "Satispay" },
]

/**
 * Every way to pay this person, one tab each — the coordinates only. A
 * profile link has no amount: that belongs to a request, whose own link
 * (/pay/{token}) carries it. The transfer QR is valid without one, and the
 * payer's banking app asks for the amount itself.
 */
export async function ProfileMethods({
	methods,
}: {
	methods: readonly PublicPayee[]
}) {
	const t = await getTranslations("pay")
	const common = await getTranslations("common")
	const copy = { label: common("copy"), copied: common("copied") }
	const tabs: MethodTab[] = []

	for (const [index, payee] of methods.entries()) {
		if (payee.iban && payee.holderName) {
			const bank = bankFromIban(payee.iban)
			const qr = await renderEpcQrSvg({
				holderName: payee.holderName,
				iban: payee.iban,
				reference: "",
				bic: payee.bic,
			})

			tabs.push({
				id: `iban-${index}`,
				label: bank?.name ?? t("methodBank"),
				panel: (
					<div className="flex flex-col items-center gap-4 px-5 pb-6 pt-5">
						<Qr svg={qr} caption={t("qrUnavailable")} />
						<dl className="flex w-full flex-col divide-y divide-paper-300">
							<DetailRow
								label={t("holder")}
								value={payee.holderName}
							/>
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
										size="xs"
									/>
								}
							/>
							{payee.bic ? (
								<DetailRow
									label="BIC"
									mono
									value={payee.bic}
								/>
							) : null}
						</dl>
					</div>
				),
			})
		}

		for (const handle of HANDLES) {
			const value = payee[handle.key]
			if (!value) {
				continue
			}

			const href = handleLink(handle.method, value)
			tabs.push({
				id: `${handle.method}-${index}`,
				label: handle.label,
				panel: (
					<div className="flex flex-col items-center gap-4 px-5 pb-6 pt-5">
						<Qr
							svg={await renderLinkQrSvg(href)}
							caption={t("qrUnavailable")}
						/>
						<ButtonLink
							href={href}
							target="_blank"
							rel="noopener noreferrer"
							size="lg"
							className="w-full"
						>
							{t("open")} {handle.label} →
						</ButtonLink>
					</div>
				),
			})
		}
	}

	return <MethodTabs tabs={tabs} />
}
