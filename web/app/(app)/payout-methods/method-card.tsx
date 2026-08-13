import { getTranslations } from "next-intl/server"

import {
	deletePayoutMethodAction,
	setDefaultPayoutMethodAction,
} from "@/app/(app)/payout-methods/actions"
import { Button } from "@/components/ui/button"
import { Card } from "@/components/ui/card"
import { bankFromIban, formatIban } from "@/lib/banks/from-iban"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { NotificationSource } from "@/lib/api/types"
import { ReconciliationLink } from "@/app/(app)/payout-methods/reconciliation-link"
import { methodsOf } from "@/lib/payouts/method"

/**
 * One card per configured method, shaped by what that method is rather than by
 * the record's uniform field list — an IBAN wants to be read back in groups of
 * four against a bank statement, a handle wants to be a link you can click to
 * check it points at the right profile.
 */
export async function MethodCard({
	account,
	sources,
}: {
	account: PayoutAccount
	sources: readonly NotificationSource[]
}) {
	const t = await getTranslations("payoutMethods")
	const kinds = methodsOf(account)
	const bank = account.iban ? bankFromIban(account.iban) : null

	return (
		<Card className="space-y-3">
			<div className="flex flex-wrap items-baseline justify-between gap-2">
				<h3 className="text-base font-extrabold">
					{bank?.name ?? account.displayName}
				</h3>
				{account.isDefault ? (
					<span className="border-2 border-black bg-golden-bell-300 px-2 py-0.5 text-xs font-bold">
						{t("default")}
					</span>
				) : null}
			</div>

			{account.iban ? (
				<div className="space-y-1">
					<code className="block font-token text-sm">
						{formatIban(account.iban)}
					</code>
					<p className="text-xs text-neutral-600">
						{account.holderName}
						{account.bic ? ` · ${account.bic}` : ""}
					</p>
				</div>
			) : null}

			{account.payPalHandle ? (
				<HandleRow
					label="PayPal"
					handle={account.payPalHandle}
					href={`https://paypal.me/${account.payPalHandle}`}
				/>
			) : null}

			{account.satispayHandle ? (
				<HandleRow
					label="Satispay"
					handle={account.satispayHandle}
					href={`https://www.satispay.com/app/pay/${account.satispayHandle}`}
				/>
			) : null}

			{/*
			 * Only the bank transfer reconciles itself, and saying so on the
			 * card is the honest place: it is the difference between a method
			 * that closes the loop and one whose confirmation arrives some
			 * other way.
			 */}
			{kinds.includes("iban") ? (
				<p className="border-l-4 border-black bg-golden-bell-50 px-3 py-2 text-xs">
					{account.supportsSepaQr
						? t("qrReady")
						: t("qrUnavailable")}
				</p>
			) : null}

			{account.iban ? (
				<ReconciliationLink
					iban={account.iban}
					sources={sources}
				/>
			) : null}

			<div className="flex flex-wrap gap-2 pt-1">
				{!account.isDefault ? (
					<form action={setDefaultPayoutMethodAction}>
						<input
							type="hidden"
							name="id"
							value={account.id}
						/>
						<Button
							type="submit"
							variant="outline"
							size="sm"
						>
							{t("makeDefault")}
						</Button>
					</form>
				) : null}
				<form action={deletePayoutMethodAction}>
					<input
						type="hidden"
						name="id"
						value={account.id}
					/>
					<Button type="submit" variant="ghost" size="sm">
						{t("remove")}
					</Button>
				</form>
			</div>
		</Card>
	)
}

function HandleRow({
	label,
	handle,
	href,
}: {
	label: string
	handle: string
	href: string
}) {
	return (
		<p className="text-sm">
			<span className="font-semibold">{label}</span>{" "}
			<a
				href={href}
				target="_blank"
				rel="noopener noreferrer"
				className="font-token underline underline-offset-2"
			>
				{handle}
			</a>
		</p>
	)
}
