import { getTranslations } from "next-intl/server"

import {
	deletePayoutAccountAction,
	setDefaultPayoutAccountAction,
} from "@/app/(app)/settings/payout-actions"
import { PayoutAccountForm } from "@/app/(app)/settings/payout-form"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card, CardTitle } from "@/components/ui/card"
import type { PayoutAccount } from "@/lib/api/payouts"

/**
 * Where the owner's money arrives, and therefore what a payer is shown. One
 * account is always the default; a payment can name a different one, which is
 * what lets somebody invoice from two accounts without making everyone else
 * choose.
 */
export async function PayoutAccounts({
	accounts,
}: {
	accounts: PayoutAccount[]
}) {
	const t = await getTranslations("payouts")

	return (
		<Card className="space-y-4">
			<CardTitle>{t("title")}</CardTitle>
			<p className="text-sm text-neutral-700">{t("hint")}</p>

			{accounts.length === 0 ? (
				<p className="text-sm text-neutral-600">
					{t("empty")}
				</p>
			) : (
				<ul className="space-y-2">
					{accounts.map((account) => (
						<li
							key={account.id}
							className="space-y-2 border-2 border-black bg-golden-bell-50 px-3 py-2"
						>
							<div className="flex flex-wrap items-center gap-x-3 gap-y-1">
								<span className="text-sm font-bold">
									{account.displayName}
								</span>
								{account.isDefault ? (
									<Badge className="bg-green-300">
										{t("default")}
									</Badge>
								) : null}
								{account.supportsSepaQr ? (
									<Badge className="bg-golden-bell-200">
										{t("qrReady")}
									</Badge>
								) : null}
							</div>

							<dl className="grid gap-x-4 gap-y-1 text-xs sm:grid-cols-2">
								{account.iban ? (
									<div>
										<dt className="font-semibold">
											{t("iban")}
										</dt>
										<dd className="font-token break-all">
											{account.iban}
										</dd>
									</div>
								) : null}
								{account.payPalHandle ? (
									<div>
										<dt className="font-semibold">
											PayPal
										</dt>
										<dd className="break-all">
											{account.payPalHandle}
										</dd>
									</div>
								) : null}
								{account.satispayHandle ? (
									<div>
										<dt className="font-semibold">
											Satispay
										</dt>
										<dd className="break-all">
											{account.satispayHandle}
										</dd>
									</div>
								) : null}
							</dl>

							<div className="flex flex-wrap gap-2">
								{account.isDefault ? null : (
									<form
										action={
											setDefaultPayoutAccountAction
										}
									>
										<input
											type="hidden"
											name="id"
											value={account.id}
										/>
										<Button
											type="submit"
											variant="ghost"
											size="sm"
										>
											{t("makeDefault")}
										</Button>
									</form>
								)}
								<form
									action={deletePayoutAccountAction}
								>
									<input
										type="hidden"
										name="id"
										value={account.id}
									/>
									<Button
										type="submit"
										variant="ghost"
										size="sm"
									>
										{t("delete")}
									</Button>
								</form>
							</div>
						</li>
					))}
				</ul>
			)}

			<PayoutAccountForm />
		</Card>
	)
}
