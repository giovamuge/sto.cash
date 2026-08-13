import { notFound } from "next/navigation"
import { getFormatter, getTranslations } from "next-intl/server"

import { resendSourceVerificationAction } from "@/app/(app)/banks/actions"
import { TemplateSection } from "@/app/(app)/banks/[id]/template-section"
import { CopyButton } from "@/components/copy-button"
import { ConnectionStateBadge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card, CardTitle } from "@/components/ui/card"
import { ApiError } from "@/lib/api/client"
import {
	getNotificationSource,
	getSourceFilter,
	listTemplates,
} from "@/lib/api/notification-sources"

const FILTER_HELP = {
	Gmail: "gmailHelp",
	Sieve: "sieveHelp",
	Manual: "manualHelp",
} as const

export default async function BankPage({
	params,
}: {
	params: Promise<{ id: string }>
}) {
	const t = await getTranslations("banks")
	const common = await getTranslations("common")
	const format = await getFormatter()
	const { id } = await params

	const source = await getNotificationSource(id).catch((error) => {
		if (error instanceof ApiError && error.isNotFound) {
			notFound()
		}
		throw error
	})

	// The filter and templates are independent of each other; fetching them
	// together costs one round trip instead of two sequential ones.
	const [filter, templates] = await Promise.all([
		getSourceFilter(id).catch(() => null),
		listTemplates(id).catch(() => []),
	])

	return (
		<div className="mx-auto max-w-2xl space-y-6">
			<Card className="space-y-3">
				<div className="flex flex-wrap items-center justify-between gap-3">
					<CardTitle>{source.displayName}</CardTitle>
					<ConnectionStateBadge
						state={source.state}
						label={t(`state.${source.state}`)}
					/>
				</div>

				<dl className="grid gap-x-6 gap-y-2 text-sm sm:grid-cols-2">
					<div>
						<dt className="font-semibold">
							{t("senderPattern")}
						</dt>
						<dd className="font-token break-all">
							{source.senderPattern}
						</dd>
					</div>
					<div>
						<dt className="font-semibold">
							{t("mailboxAddress")}
						</dt>
						<dd className="break-all">
							{source.mailboxAddress}
						</dd>
					</div>
				</dl>

				{source.state === "Pending" ? (
					<form action={resendSourceVerificationAction}>
						<input
							type="hidden"
							name="id"
							value={source.id}
						/>
						<Button
							type="submit"
							variant="outline"
							size="sm"
						>
							{t("filter.download")}
						</Button>
					</form>
				) : (
					<p className="text-xs text-neutral-600">
						{source.verifiedAt
							? format.dateTime(
									new Date(source.verifiedAt),
									{
										dateStyle: "medium",
									},
								)
							: null}
					</p>
				)}
			</Card>

			{filter ? (
				<Card className="space-y-3">
					<CardTitle>{t("filter.title")}</CardTitle>
					<p className="text-sm">
						{t(
							`filter.${FILTER_HELP[source.filterFormat]}`,
						)}
					</p>
					{source.filterFormat === "Gmail" ? (
						<p className="border-2 border-black bg-golden-bell-100 p-2 text-xs font-semibold">
							{t("filter.forwardingNote")}
						</p>
					) : null}
					<pre className="max-h-72 overflow-auto border-2 border-black bg-neutral-50 p-3 text-xs">
						{filter}
					</pre>
					<CopyButton
						value={filter}
						label={common("copy")}
						copiedLabel={common("copied")}
					/>
				</Card>
			) : null}

			<TemplateSection
				sourceId={source.id}
				templates={templates}
			/>
		</div>
	)
}
