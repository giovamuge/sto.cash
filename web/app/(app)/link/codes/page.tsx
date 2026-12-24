import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { CodeForm } from "@/app/(app)/link/codes/code-form"
import { CodeLink } from "@/app/(app)/link/codes/code-link"
import { CodeStatus } from "@/app/(app)/link/codes/code-status"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { EmptyState } from "@/components/ui/section-parts"
import { listPaymentCodes } from "@/lib/api/payment-codes"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getProfile } from "@/lib/api/profile"
import { formatMoney } from "@/lib/format"

/**
 * Payment codes: one price per kind of order, each with a link that anyone
 * can open to ask for a payment of it. They hang off the public link, whose
 * name is the first half of every code's address.
 */
export default async function CodesPage() {
	const t = await getTranslations("codes")
	const format = await getFormatter()
	const [profile, codes, accounts] = await Promise.all([
		getProfile(),
		listPaymentCodes(),
		listPayoutAccounts(),
	])

	return (
		<>
			<PageHeader
				title={t("title")}
				back={{ href: "/link", label: t("back") }}
			/>
			<PageBody width="narrow">
				<p className="text-lead text-ink-700">{t("intro")}</p>

				{!profile ? (
					<Section
						title={t("needsLinkTitle")}
						tone="action"
					>
						<EmptyState
							action={
								<ButtonLink href="/link">
									{t("needsLinkAction")}
								</ButtonLink>
							}
						>
							{t("needsLink")}
						</EmptyState>
					</Section>
				) : (
					<>
						<Section
							title={t("listTitle")}
							bodyClassName="px-4 py-1"
						>
							{codes.length === 0 ? (
								<EmptyState>{t("empty")}</EmptyState>
							) : (
								<ul>
									{codes.map((code) => (
										<li
											key={code.id}
											className="flex flex-col gap-2 border-t-1.5 border-paper-300 py-3 first:border-t-0"
										>
											<div className="flex items-center justify-between gap-3">
												<Link
													href={`/link/codes/${code.id}`}
													className="min-w-0 truncate text-lead font-bold"
												>
													<span className="font-mono">
														{code.code}
													</span>{" "}
													· {code.title}
												</Link>
												<span className="text-lead font-bold tabular-nums">
													{formatMoney(
														format,
														code.amount,
														code.currency,
													)}
												</span>
											</div>
											<div className="flex flex-wrap items-center gap-2 text-meta text-ink-600">
												<CodeStatus
													availability={
														code.availability
													}
												/>
												<span>
													{t("issued", {
														count: code.issuedCount,
													})}
												</span>
											</div>
											<CodeLink
												slug={profile.slug}
												code={code.code}
											/>
										</li>
									))}
								</ul>
							)}
						</Section>

						<Section
							title={t("newTitle")}
							tone="action"
							bodyClassName="p-4"
						>
							<CodeForm
								code={null}
								accounts={accounts.map((account) => ({
									id: account.id,
									displayName: account.displayName,
								}))}
							/>
						</Section>
					</>
				)}
			</PageBody>
		</>
	)
}
