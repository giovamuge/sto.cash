import { notFound } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { CodeForm } from "@/app/(app)/link/codes/code-form"
import { CodeLink } from "@/app/(app)/link/codes/code-link"
import { CodeStatus } from "@/app/(app)/link/codes/code-status"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { ApiError } from "@/lib/api/client"
import { getPaymentCode } from "@/lib/api/payment-codes"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getProfile } from "@/lib/api/profile"
import { publicUrl } from "@/lib/public-url"

/**
 * One code: its link, how to prefill it from another tool, and its settings.
 * Editing changes only payments created from now on.
 */
export default async function CodePage({
	params,
}: {
	params: Promise<{ id: string }>
}) {
	const { id } = await params
	const t = await getTranslations("codes")
	const code = await getPaymentCode(id).catch((error: unknown) => {
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})
	const [profile, accounts] = await Promise.all([
		getProfile(),
		listPayoutAccounts(),
	])
	const example = profile
		? `${publicUrl(`/${profile.slug}/${code.code}`)}?ref=ORD123&name=Mario%20Rossi&email=mario%40example.com`
		: null

	return (
		<>
			<PageHeader
				title={code.code}
				back={{ href: "/link/codes", label: t("title") }}
				aside={
					<CodeStatus availability={code.availability} />
				}
			/>
			<PageBody width="narrow">
				{profile && example ? (
					<Section
						title={t("linkTitle")}
						bodyClassName="p-4"
					>
						<div className="flex flex-col gap-3">
							<CodeLink
								slug={profile.slug}
								code={code.code}
								variant="row"
							/>
							<p className="text-meta text-ink-700">
								{t("prefillHint")}
							</p>
							<code className="break-all font-mono text-meta">
								{example}
							</code>
							<p className="text-meta text-ink-600">
								{t("issued", {
									count: code.issuedCount,
								})}
							</p>
						</div>
					</Section>
				) : null}
				<Section
					title={t("settingsTitle")}
					bodyClassName="p-4"
				>
					<CodeForm
						code={code}
						accounts={accounts.map((account) => ({
							id: account.id,
							displayName: account.displayName,
						}))}
					/>
				</Section>
			</PageBody>
		</>
	)
}
