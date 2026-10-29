import { getTranslations } from "next-intl/server"

import {
	resolveStep,
	stepsFor,
} from "@/app/(app)/email/connect/resolve-step"
import { StepBanks } from "@/app/(app)/email/connect/step-banks"
import { StepDone } from "@/app/(app)/email/connect/step-done"
import { StepEmail } from "@/app/(app)/email/connect/step-email"
import { StepFilter } from "@/app/(app)/email/connect/step-filter"
import { StepForward } from "@/app/(app)/email/connect/step-forward"
import { StepVerify } from "@/app/(app)/email/connect/step-verify"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Stepper } from "@/components/ui/stepper"
import { getConnectedMailbox } from "@/lib/api/connected-mailboxes"
import { getIngestionStatus } from "@/lib/api/ingestion"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { BANK_CATALOG } from "@/lib/banks/catalog"
import { suggestCatalogBank } from "@/lib/banks/suggest"

type Params = {
	mailbox?: string
	account?: string
	confirmed?: string
	/** When the probe went out, as epoch milliseconds. */
	probe?: string
}

/**
 * Connecting an email, one step at a time. The URL carries only ids; which
 * step to show is decided from the server's records every render, so the
 * flow can be left and resumed at any point.
 */
export default async function ConnectEmailPage({
	searchParams,
}: {
	searchParams: Promise<Params>
}) {
	const t = await getTranslations("connect")
	const params = await searchParams
	const [status, accounts, mailbox] = await Promise.all([
		getIngestionStatus(),
		listPayoutAccounts().catch(() => []),
		params.mailbox
			? getConnectedMailbox(params.mailbox).catch(() => null)
			: null,
	])
	const selfHosted = status.deploymentMode === "SelfHosted"
	const sources = mailbox
		? (await listNotificationSources().catch(() => [])).filter(
				(source) => source.connectedMailboxId === mailbox.id,
			)
		: []

	const sentAt = Number(params.probe)
	const step = resolveStep({
		selfHosted,
		mailbox,
		sources,
		forwardingConfirmed: params.confirmed === "1",
		probeSent: Number.isFinite(sentAt) && sentAt > 0,
	})
	const steps = stepsFor(selfHosted, mailbox?.provider ?? "Gmail")
	const current =
		step === "done" ? steps.length : steps.indexOf(step)
	const here = new URLSearchParams(
		mailbox ? { mailbox: mailbox.id } : {},
	)
	if (params.account) {
		here.set("account", params.account)
	}

	return (
		<>
			<PageHeader
				title={t(`steps.${step}.title`)}
				subtitle={t(`steps.${step}.subtitle`)}
				aside={
					<ButtonLink
						href={
							mailbox
								? `/email/${mailbox.id}`
								: "/email"
						}
						variant="ghost"
						size="sm"
					>
						✕ {t("close")}
					</ButtonLink>
				}
			/>
			<PageBody>
				<section className="section-shell">
					<Stepper
						steps={steps.map((name) =>
							t(`steps.${name}.label`),
						)}
						current={current}
					/>
					{step === "email" ? (
						<StepEmail
							account={params.account}
							selfHosted={selfHosted}
						/>
					) : null}
					{step === "banks" && mailbox ? (
						<StepBanks
							catalog={BANK_CATALOG}
							mailboxId={mailbox.id}
							linked={[]}
							account={params.account}
							suggested={suggestCatalogBank(
								accounts.find(
									(entry) =>
										entry.id === params.account,
								),
							)}
						/>
					) : null}
					{step === "forward" && mailbox ? (
						<StepForward
							mailbox={mailbox}
							next={`/email/connect?${here}&confirmed=1`}
							retry={`/email/connect?${here}`}
						/>
					) : null}
					{step === "filter" && mailbox ? (
						<StepFilter
							mailbox={mailbox}
							sources={sources}
						/>
					) : null}
					{step === "verify" && mailbox ? (
						<StepVerify
							mailbox={mailbox}
							sentAt={sentAt}
							back={`/email/connect?${here}&confirmed=1`}
						/>
					) : null}
					{step === "done" && mailbox ? (
						<StepDone mailbox={mailbox} />
					) : null}
				</section>
			</PageBody>
		</>
	)
}
