import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { BankForm } from "@/app/(app)/banks/bank-form"
import { ConnectionStateBadge } from "@/components/ui/badge"
import { Card, CardTitle } from "@/components/ui/card"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { BANK_CATALOG } from "@/lib/banks/catalog"

export default async function BanksPage() {
	const t = await getTranslations("banks")

	const sources = await listNotificationSources()

	return (
		<div className="mx-auto max-w-2xl space-y-6">
			<h1 className="text-2xl font-extrabold">{t("title")}</h1>

			{sources.length > 0 ? (
				<Card className="space-y-3">
					<CardTitle>{t("list")}</CardTitle>
					<ul className="space-y-2">
						{sources.map((source) => (
							<li key={source.id}>
								<Link
									href={`/banks/${source.id}`}
									className="flex flex-wrap items-center gap-x-4 gap-y-1 border-2 border-black bg-golden-bell-50 px-3 py-2 hover:bg-golden-bell-100"
								>
									<span className="text-sm font-bold">
										{source.displayName}
									</span>
									<code className="font-token text-xs text-neutral-600">
										{source.senderPattern}
									</code>
									<span className="ml-auto">
										<ConnectionStateBadge
											state={source.state}
											label={t(
												`state.${source.state}`,
											)}
										/>
									</span>
								</Link>
							</li>
						))}
					</ul>
				</Card>
			) : null}

			<Card className="space-y-4">
				<CardTitle>{t("add")}</CardTitle>
				{sources.length === 0 ? (
					<p className="text-sm text-neutral-700">
						{t("empty")}
					</p>
				) : null}
				<BankForm catalog={BANK_CATALOG} />
			</Card>
		</div>
	)
}
