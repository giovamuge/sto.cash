import { getTranslations } from "next-intl/server"

import { NewAccount } from "@/app/(app)/payout-methods/new/new-account"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { me } from "@/lib/api/auth"

/**
 * Adding a way to be paid. The type is picked first (or recognised from what
 * is pasted into the IBAN or handle field), and the form asks only for what
 * that type needs.
 */
export default async function NewAccountPage() {
	const t = await getTranslations("payoutMethods")
	const user = await me()

	return (
		<>
			<PageHeader
				back={{ href: "/payout-methods", label: t("title") }}
				title={t("new.title")}
			/>

			<PageBody width="form">
				<NewAccount
					defaultHolder={user.displayName ?? undefined}
				/>
			</PageBody>
		</>
	)
}
