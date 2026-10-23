import { getTranslations } from "next-intl/server"

import { RequestWizard } from "@/app/(app)/payments/new/request-wizard"
import { QuickAdd } from "@/app/(app)/payout-methods/quick-add"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { me } from "@/lib/api/auth"
import { listPayoutAccounts } from "@/lib/api/payouts"

/**
 * Asking someone for money. The one prerequisite — somewhere for the money to
 * arrive — is met on this same page when it is missing, rather than by sending
 * the owner away to another section and hoping they come back.
 */
export default async function NewRequestPage({
	searchParams,
}: {
	searchParams: Promise<{ account?: string }>
}) {
	const t = await getTranslations("request")
	const [accounts, user, { account }] = await Promise.all([
		listPayoutAccounts(),
		me(),
		searchParams,
	])

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={
					accounts.length === 0
						? t("needAccount")
						: t("subtitle")
				}
				aside={
					<ButtonLink
						href="/payments"
						variant="ghost"
						size="sm"
					>
						✕ {t("close")}
					</ButtonLink>
				}
			/>

			<PageBody>
				{accounts.length === 0 ? (
					<Section
						title={t("firstAccount").toUpperCase()}
						tone="action"
					>
						<QuickAdd
							defaultHolder={
								user.displayName ?? undefined
							}
						/>
					</Section>
				) : (
					<RequestWizard
						accounts={accounts}
						defaultAccountId={account}
					/>
				)}
			</PageBody>
		</>
	)
}
