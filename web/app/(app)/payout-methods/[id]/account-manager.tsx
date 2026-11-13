import { getTranslations } from "next-intl/server"

import {
	DataRow,
	SettingRow,
} from "@/app/(app)/payout-methods/[id]/data-row"
import { EditableAccount } from "@/app/(app)/payout-methods/editable-account"
import { setDefaultPayoutAccountAction } from "@/app/(app)/payout-methods/actions"
import { ActionForm } from "@/components/action-form"
import { CopyButton } from "@/components/copy-button"
import { Switch } from "@/components/ui/switch"
import type { PayoutAccount } from "@/lib/api/payouts"
import { formatIban } from "@/lib/banks/iban"
import { displayKindOf, handleOf } from "@/lib/payouts/method"

/**
 * The account's own facts and its default setting, as the design's "Dati del
 * conto": editing in place and making it the default are the same server
 * actions as before. The default switch only turns on — another account takes
 * the place when it is made the default.
 */
export async function AccountManager({
	account,
}: {
	account: PayoutAccount
}) {
	const t = await getTranslations("account")
	const common = await getTranslations("common")
	const kind = displayKindOf(account)
	const identifier = account.iban
		? formatIban(account.iban)
		: (handleOf(account) ?? "")

	return (
		<EditableAccount account={account} kind={kind}>
			<div>
				<DataRow label={t("row.name")}>
					{account.displayName}
				</DataRow>
				{account.holderName ? (
					<DataRow label={t("row.holder")}>
						{account.holderName}
					</DataRow>
				) : null}
				<DataRow
					label={
						account.iban ? t("row.iban") : t("row.handle")
					}
					mono
					action={
						<CopyButton
							value={identifier}
							label={common("copy")}
							copiedLabel={common("copied")}
							accessibleLabel={common("copyNamed", {
								name: account.iban
									? t("row.iban")
									: t("row.handle"),
							})}
							variant="ghost"
							size="xs"
						/>
					}
				>
					{identifier}
				</DataRow>
				{account.bic ? (
					<DataRow label={t("row.bic")} mono>
						{account.bic}
					</DataRow>
				) : null}
			</div>

			<ActionForm action={setDefaultPayoutAccountAction}>
				<input type="hidden" name="id" value={account.id} />
				<SettingRow
					title={t("default.title")}
					hint={t("default.hint")}
				>
					<Switch
						checked={account.isDefault}
						locked={account.isDefault}
						label={t("default.title")}
					/>
				</SettingRow>
			</ActionForm>
		</EditableAccount>
	)
}
