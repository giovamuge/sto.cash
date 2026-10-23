import { getTranslations } from "next-intl/server"

import {
	resolveStep,
	stepsFor,
} from "@/app/(app)/banks/connect/resolve-step"
import { StepBank } from "@/app/(app)/banks/connect/step-bank"
import { StepDone } from "@/app/(app)/banks/connect/step-done"
import { StepEmail } from "@/app/(app)/banks/connect/step-email"
import { StepFilter } from "@/app/(app)/banks/connect/step-filter"
import { StepForward } from "@/app/(app)/banks/connect/step-forward"
import { StepVerify } from "@/app/(app)/banks/connect/step-verify"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Stepper } from "@/components/ui/stepper"
import {
	getConnectedMailbox,
	listConnectedMailboxes,
} from "@/lib/api/connected-mailboxes"
import { getIngestionStatus } from "@/lib/api/ingestion"
import { getNotificationSource } from "@/lib/api/notification-sources"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { BANK_CATALOG } from "@/lib/banks/catalog"
import { suggestCatalogBank } from "@/lib/banks/suggest"

type Params = {
	mailbox?: string
	source?: string
	account?: string
	confirmed?: string
	probe?: string
	/** What Google's round trip came back with, when it was not a success. */
	gmail?: string
}

/**
 * Connecting a bank's notifications, one step at a time. The URL carries only
 * ids; which step to show is decided from the server's records every render,
 * so the flow can be left and resumed at any point.
 */
export default async function ConnectPage({
	searchParams,
}: {
	searchParams: Promise<Params>
}) {
	const t = await getTranslations("connect")
	const params = await searchParams
	const [status, accounts] = await Promise.all([
		getIngestionStatus(),
		listPayoutAccounts().catch(() => []),
	])
	const selfHosted = status.deploymentMode === "SelfHosted"

	const source = params.source
		? await getNotificationSource(params.source).catch(() => null)
		: null
	const mailboxId = source?.connectedMailboxId ?? params.mailbox
	const mailbox = mailboxId
		? await getConnectedMailbox(mailboxId).catch(() => null)
		: null

	const step = resolveStep({
		selfHosted,
		mailbox,
		source,
		forwardingConfirmed: params.confirmed === "1",
		probeSent: params.probe === "1",
	})
	const direct = mailbox?.method === "Direct"
	const steps = stepsFor(
		selfHosted,
		mailbox?.provider ?? "Gmail",
		direct,
	)
	const current =
		step === "done" ? steps.length : steps.indexOf(step)
	const account =
		params.account ?? source?.payoutAccountId ?? undefined
	const query = new URLSearchParams({
		...(mailbox ? { mailbox: mailbox.id } : {}),
	})
	if (account) {
		query.set("account", account)
	}

	return (
		<>
			<PageHeader
				title={t(`steps.${step}.title`)}
				subtitle={t(`steps.${step}.subtitle`)}
				aside={
					<ButtonLink
						href="/banks"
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
							mailboxes={await listConnectedMailboxes().catch(
								() => [],
							)}
							account={account}
							selfHosted={selfHosted}
							gmail={params.gmail}
						/>
					) : null}
					{step === "forward" && mailbox ? (
						<StepForward
							mailbox={mailbox}
							next={`/banks/connect?${query}&confirmed=1`}
						/>
					) : null}
					{step === "bank" && mailbox ? (
						<StepBank
							catalog={BANK_CATALOG}
							mailboxId={mailbox.id}
							filterFormat={
								selfHosted || direct
									? "Manual"
									: mailbox.provider
							}
							account={account}
							suggested={suggestCatalogBank(
								accounts.find(
									(entry) => entry.id === account,
								),
							)}
						/>
					) : null}
					{step === "filter" && source ? (
						<StepFilter source={source} />
					) : null}
					{step === "verify" && source ? (
						<StepVerify source={source} />
					) : null}
					{step === "done" && source && mailbox ? (
						<StepDone
							source={source}
							mailboxId={mailbox.id}
						/>
					) : null}
				</section>
			</PageBody>
		</>
	)
}
