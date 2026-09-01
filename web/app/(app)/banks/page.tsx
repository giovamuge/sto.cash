import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { BankForm } from "@/app/(app)/banks/bank-form"
import { PollStatus } from "@/components/poll-status"
import { ConnectionStateBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { BANK_CATALOG } from "@/lib/banks/catalog"

export default async function BanksPage({
	searchParams,
}: {
	searchParams: Promise<{
		account?: string
		sender?: string
		name?: string
	}>
}) {
	const t = await getTranslations("banks")
	const { account, sender, name } = await searchParams

	const [sources, accounts] = await Promise.all([
		listNotificationSources(),
		listPayoutAccounts(),
	])

	const accountName = new Map(
		accounts.map((entry) => [entry.id, entry.displayName]),
	)

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={<PollStatus />}
			/>

			<PageBody>
				<div>
					<ButtonLink
						href="/payout-methods"
						variant="outline"
						size="sm"
					>
						← {t("backToAccounts")}
					</ButtonLink>
				</div>

				<Section title={t("registeredSenders").toUpperCase()}>
					{sources.length === 0 ? (
						<p className="px-4 py-10 text-center text-xs text-ink-600">
							{t("empty")}
						</p>
					) : (
						sources.map((source) => (
							<div
								key={source.id}
								className="grid items-center gap-4 border-b border-paper-300 px-4 py-3.5 last:border-b-0 transition-colors hover:bg-paper-100 lg:grid-cols-[1fr_150px_200px_120px]"
							>
								<div className="min-w-0">
									<div className="text-[15px] font-bold">
										{source.displayName}
									</div>
									<div className="mt-1 truncate font-mono text-[11px] text-ink-700">
										from:{source.senderPattern}
										{source.contentKeywords
											.length > 0
											? ` {${source.contentKeywords.join(" ")}}`
											: ""}
									</div>
									<div className="mt-1 text-[11px] text-ink-600">
										{describeLabels(source, t)}
									</div>
								</div>

								<div className="text-xs text-ink-700">
									{(source.payoutAccountId &&
										accountName.get(
											source.payoutAccountId,
										)) ??
										t("noLinkedAccount")}
								</div>

								<div>
									<ConnectionStateBadge
										state={source.state}
										label={t(
											`state.${source.state}`,
										)}
									/>
									<div className="mt-1.5 text-[10px] text-ink-600">
										{source.state === "Pending"
											? t("awaitingProbe")
											: `${source.filterFormat} · ${source.mailboxAddress}`}
									</div>
								</div>

								<Link
									href={`/banks/${source.id}`}
									className="no-underline"
								>
									<span className="press inline-flex h-8 items-center justify-center rounded-full border-2 border-ink px-3 text-[10px] font-bold hover:bg-ink hover:text-paper-100">
										{t("getFilter")}
									</span>
								</Link>
							</div>
						))
					)}
				</Section>

				<Section
					title="POST /notification-sources"
					tone="action"
				>
					<BankForm
						catalog={BANK_CATALOG}
						accounts={accounts}
						defaultAccountId={account}
						defaultSenderPattern={sender}
						defaultName={name}
					/>
				</Section>
			</PageBody>
		</>
	)
}

/** What the parser will try for this sender, beyond the built-in patterns. */
function describeLabels(
	source: {
		amountLabel: string | null
		ibanLabel: string | null
		debtorLabel: string | null
	},
	t: (key: string) => string,
): string {
	const overrides = [
		source.amountLabel,
		source.ibanLabel,
		source.debtorLabel,
	].filter(Boolean)

	return overrides.length > 0
		? `${t("overrides")}: ${overrides.join(" / ")}`
		: t("genericExtraction")
}
