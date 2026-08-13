import { getTranslations } from "next-intl/server"

import { Card, CardTitle } from "@/components/ui/card"
import type { PayoutAccount } from "@/lib/api/payouts"
import { formatIban } from "@/lib/banks/from-iban"
import { payPalLink, satispayLink } from "@/lib/pay/epc"
import { renderEpcQrSvg } from "@/lib/pay/qr"

/** A representative amount, so the QR encodes something scannable. */
const SAMPLE_AMOUNT = 42.5
const SAMPLE_TOKEN = "PAYX7K29Q4M"

/**
 * What the payer will actually see, built from the methods already configured
 * rather than from anything typed again here.
 *
 * The point is to be checkable before a real payment depends on it: scan the QR
 * with your own banking app and confirm it pre-fills your IBAN, follow the
 * PayPal link and confirm it lands on your profile. A wrong handle is otherwise
 * discovered by the first person who tries to pay you.
 */
export async function PayoutPreview({
	accounts,
}: {
	accounts: readonly PayoutAccount[]
}) {
	const t = await getTranslations("settings")

	if (accounts.length === 0) {
		return null
	}

	return (
		<Card className="space-y-4">
			<div className="space-y-1">
				<CardTitle>{t("preview.title")}</CardTitle>
				<p className="text-sm text-neutral-700">
					{t("preview.hint", {
						amount: SAMPLE_AMOUNT.toFixed(2),
					})}
				</p>
			</div>

			<div className="stagger-nbrtlsm space-y-4">
				{accounts.map((account) => (
					<AccountPreview
						key={account.id}
						account={account}
					/>
				))}
			</div>
		</Card>
	)
}

async function AccountPreview({
	account,
}: {
	account: PayoutAccount
}) {
	const t = await getTranslations("settings")

	const qr =
		account.iban && account.holderName
			? await renderEpcQrSvg({
					holderName: account.holderName,
					iban: account.iban,
					amount: SAMPLE_AMOUNT,
					reference: SAMPLE_TOKEN,
					bic: account.bic,
				})
			: null

	return (
		<div className="border-2 border-black bg-golden-bell-50 p-3">
			<h3 className="text-sm font-extrabold">
				{account.displayName}
			</h3>

			{account.iban ? (
				<div className="mt-2 flex flex-wrap items-start gap-4">
					{qr ? (
						// The library's own SVG markup, built on the server
						// from values this user entered — no third-party
						// string reaches this.
						<div
							className="shrink-0 border-2 border-black bg-white p-1 [&>svg]:block [&>svg]:h-32 [&>svg]:w-32"
							dangerouslySetInnerHTML={{ __html: qr }}
						/>
					) : null}
					<div className="min-w-0 space-y-1 text-xs">
						<code className="block font-token break-all">
							{formatIban(account.iban)}
						</code>
						<p className="text-neutral-600">
							{account.holderName}
						</p>
						<p className="text-neutral-600">
							{t("preview.reference")}:{" "}
							<code className="font-token">
								{SAMPLE_TOKEN}
							</code>
						</p>
						{qr ? null : (
							<p className="font-semibold">
								{t("preview.qrUnavailable")}
							</p>
						)}
					</div>
				</div>
			) : null}

			<div className="mt-2 flex flex-wrap gap-3 text-xs">
				{account.payPalHandle ? (
					<TestLink
						label="PayPal"
						href={payPalLink(
							account.payPalHandle,
							SAMPLE_AMOUNT,
						)}
					/>
				) : null}
				{account.satispayHandle ? (
					<TestLink
						label="Satispay"
						href={satispayLink(account.satispayHandle)}
					/>
				) : null}
			</div>
		</div>
	)
}

function TestLink({ label, href }: { label: string; href: string }) {
	return (
		<a
			href={href}
			target="_blank"
			rel="noopener noreferrer"
			className="border-2 border-black bg-white px-2 py-1 font-semibold underline underline-offset-2 hover:bg-golden-bell-100"
		>
			{label} ↗
		</a>
	)
}
