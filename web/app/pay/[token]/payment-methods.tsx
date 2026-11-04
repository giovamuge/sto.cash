import { getTranslations } from "next-intl/server"

import { bankTab } from "@/app/pay/[token]/bank-tab"
import { handleTab } from "@/app/pay/[token]/handle-tab"
import {
	MethodTabs,
	type MethodTab,
} from "@/components/payee/method-tabs"
import type { PublicPayment } from "@/lib/api/public"
import {
	payPalLink,
	revolutLink,
	satispayLink,
} from "@/lib/pay/links"

/**
 * The ways this payer can settle, one tab each.
 *
 * Every QR is rendered on the server as inline SVG, so no QR library reaches
 * the browser and there is no second request while the image loads.
 */
export async function PaymentMethods({
	payment,
}: {
	payment: PublicPayment
}) {
	const t = await getTranslations("pay")
	const payee = payment.payee

	if (!payee) {
		return (
			<p className="mx-6 mb-6 mt-4 rounded-tile border-2 border-ink bg-honey px-3 py-2.5 text-center text-xs">
				{t("noMethods")}
			</p>
		)
	}

	const tabs: MethodTab[] = []

	if (payee.iban) {
		tabs.push(await bankTab({ payment, payee, iban: payee.iban }))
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
			}),
		)
	}

	return <MethodTabs tabs={tabs} />
}
