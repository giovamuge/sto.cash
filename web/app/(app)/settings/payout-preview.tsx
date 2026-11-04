import { getFormatter, getTranslations } from "next-intl/server"

import { SectionRow } from "@/components/ui/section-parts"
import { pillClasses } from "@/components/ui/pill"
import { Section } from "@/components/ui/section"
import type { PayoutAccount } from "@/lib/api/payouts"
import { formatIban } from "@/lib/banks/iban"
import { payPalLink, satispayLink } from "@/lib/pay/links"
import { renderEpcQrSvg } from "@/lib/pay/qr"
import { formatPlainAmount } from "@/lib/format"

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
	const format = await getFormatter()

	if (accounts.length === 0) {
		return null
	}

	return (
		<Section title={t("preview.title").toUpperCase()}>
			<SectionRow as="p" className="text-xs text-ink-700">
				{t("preview.hint", {
					amount: formatPlainAmount(format, SAMPLE_AMOUNT),
				})}
			</SectionRow>
			<div className="flex flex-col gap-3 p-4">
				{accounts.map((account) => (
					<AccountPreview
						key={account.id}
						account={account}
					/>
				))}
			</div>
		</Section>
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
		<div className="rounded-tile border-2 border-ink bg-paper-100 p-3">
			<h3 className="text-xs font-bold">
				{account.displayName}
			</h3>

			{account.iban ? (
				<div className="mt-2 flex flex-wrap items-start gap-4">
					{qr ? (
						// The library's own SVG markup, built on the server
						// from values this user entered — no third-party
						// string reaches this.
						<div
							className="shrink-0 rounded-tile border-2 border-ink bg-paper-50 p-1 [&>svg]:block [&>svg]:h-28 [&>svg]:w-28"
							dangerouslySetInnerHTML={{ __html: qr }}
						/>
					) : null}
					<div className="min-w-0 space-y-1 text-xs">
						<code className="block break-all font-mono">
							{formatIban(account.iban)}
						</code>
						<p className="text-ink-600">
							{account.holderName}
						</p>
						<p className="text-ink-600">
							{t("preview.reference")}:{" "}
							<code className="font-mono">
								{SAMPLE_TOKEN}
							</code>
						</p>
						{qr ? null : (
							<p className="font-bold">
								{t("preview.qrUnavailable")}
							</p>
						)}
					</div>
				</div>
			) : null}

			<div className="mt-2 flex flex-wrap gap-2 text-xs">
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
			className={pillClasses({ className: "px-2.5 py-1" })}
		>
			{label} ↗
		</a>
	)
}
