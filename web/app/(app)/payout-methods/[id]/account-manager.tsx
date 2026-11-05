import { getTranslations } from "next-intl/server"

import { deleteAccountAndLeaveAction } from "@/app/(app)/payout-methods/[id]/actions"
import { setDefaultPayoutAccountAction } from "@/app/(app)/payout-methods/actions"
import { EditableAccount } from "@/app/(app)/payout-methods/editable-account"
import { ActionForm } from "@/components/action-form"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { SubmitButton } from "@/components/submit-button"
import { Tag } from "@/components/ui/pill"
import type { PayoutAccount } from "@/lib/api/payouts"
import { formatIban } from "@/lib/banks/iban"
import { displayKindOf, handleOf } from "@/lib/payouts/method"

/**
 * What the list used to offer on each row, now on the account's own page:
 * edit in place, make default, remove. The same server actions as before.
 */
export async function AccountManager({
	account,
}: {
	account: PayoutAccount
}) {
	const t = await getTranslations("payoutMethods")

	return (
		<EditableAccount
			account={account}
			kind={displayKindOf(account)}
			actions={
				<>
					{account.isDefault ? null : (
						<ActionForm action={setDefaultPayoutAccountAction}>
							<input type="hidden" name="id" value={account.id} />
							<SubmitButton variant="ghost" size="xs">
								☆ {t("makeDefault")}
							</SubmitButton>
						</ActionForm>
					)}
					<span className="flex-1" />
					<ConfirmSubmit
						action={deleteAccountAndLeaveAction}
						fields={{ id: account.id }}
						label={t("remove")}
						confirm={t("removeConfirm")}
						keep={t("keep")}
						size="xs"
					/>
				</>
			}
		>
			<div className="flex flex-wrap items-center gap-2">
				<span className="text-lead font-bold">
					{account.displayName}
				</span>
				{account.isDefault ? <Tag>★ {t("default")}</Tag> : null}
			</div>
			<div className="break-all font-mono text-meta font-bold">
				{account.iban ? formatIban(account.iban) : handleOf(account)}
			</div>
		</EditableAccount>
	)
}
