import { getTranslations } from "next-intl/server"

import { BankRows } from "@/components/payee/bank-rows"
import { DetailList } from "@/components/payee/detail-row"
import { MethodPanel } from "@/components/payee/method-panel"
import {
	MethodTabs,
	type MethodTab,
} from "@/components/payee/method-tabs"
import { ButtonLink } from "@/components/ui/button"
import type { PublicPayee } from "@/lib/api/public"
import { bankFromIban } from "@/lib/banks/from-iban"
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
	name,
}: {
	methods: readonly PublicPayee[]
	/** Who is paid, for the instruction under each method. */
	name: string
}) {
	const t = await getTranslations("pay")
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
					<MethodPanel
						qr={qr}
						caption={t("qrUnavailable")}
						hint={t("hintBankProfile")}
						note={t("noteBankProfile", { name })}
					>
						<DetailList>
							<BankRows
								holderName={payee.holderName}
								iban={payee.iban}
								bic={payee.bic}
								showBic
							/>
						</DetailList>
					</MethodPanel>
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
					<MethodPanel
						qr={await renderLinkQrSvg(href)}
						caption={t("qrUnavailable")}
						hint={t("hintLink")}
					>
						<ButtonLink
							href={href}
							target="_blank"
							rel="noopener noreferrer"
							size="lg"
							className="w-full"
						>
							{t("open")} {handle.label} ↗
						</ButtonLink>
					</MethodPanel>
				),
			})
		}
	}

	return <MethodTabs tabs={tabs} />
}
