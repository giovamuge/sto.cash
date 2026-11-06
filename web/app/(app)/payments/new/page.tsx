import { getTranslations } from "next-intl/server"

import { RequestForm } from "@/app/(app)/payments/new/request-form"
import { QuickAdd } from "@/app/(app)/payout-methods/quick-add"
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
	const nav = await getTranslations("nav")
	const [accounts, user, { account }] = await Promise.all([
		listPayoutAccounts(),
		me(),
		searchParams,
	])

	return (
		<>
			<PageHeader
				title={t("title")}
				back={{ href: "/payments", label: nav("payments") }}
			/>

			<PageBody>
				{accounts.length === 0 ? (
					<Section
						title={t("firstAccount")}
						className="max-w-[560px]"
					>
						<p className="px-4 pt-3 text-meta text-ink-600">
							{t("needAccount")}
						</p>
						<QuickAdd
							defaultHolder={user.displayName ?? undefined}
						/>
					</Section>
				) : (
					<RequestForm
						accounts={accounts}
						defaultAccountId={account}
					/>
				)}
			</PageBody>
		</>
	)
}
