import { getTranslations } from "next-intl/server"

import { resolveStep, stepsFor } from "@/lib/mailboxes/resolve-step"
import { connectUrl } from "@/lib/mailboxes/connect-url"
import { StepDone } from "@/app/(app)/inbox/connect/step-done"
import { StepEmail } from "@/app/(app)/inbox/connect/step-email"
import { StepFilter } from "@/app/(app)/inbox/connect/step-filter"
import { StepForward } from "@/app/(app)/inbox/connect/step-forward"
import { StepVerify } from "@/app/(app)/inbox/connect/step-verify"
import { ButtonLink } from "@/components/ui/button"
import { FormError } from "@/components/ui/field"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Stepper } from "@/components/ui/stepper"
import { getConnectedMailbox } from "@/lib/api/connected-mailboxes"
import { getIngestionStatus } from "@/lib/api/ingestion"

type Params = {
	mailbox?: string
	account?: string
	confirmed?: string
	/** When the probe went out, as epoch milliseconds. */
	probe?: string
	/** A resend the API refused: "tooMany", or anything else. */
	failed?: string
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
	const [status, mailbox] = await Promise.all([
		getIngestionStatus(),
		params.mailbox
			? getConnectedMailbox(params.mailbox).catch(() => null)
			: null,
	])
	const selfHosted = status.deploymentMode === "SelfHosted"

	const sentAt = Number(params.probe)
	const step = resolveStep({
		selfHosted,
		mailbox,
		forwardingConfirmed: params.confirmed === "1",
		probeSent: Number.isFinite(sentAt) && sentAt > 0,
	})
	const steps = stepsFor(selfHosted, mailbox?.provider ?? "Gmail")
	const current =
		step === "done" ? steps.length : steps.indexOf(step)
	const here = { mailbox: mailbox?.id, account: params.account }

	return (
		<>
			<PageHeader
				title={t(`steps.${step}.title`)}
				subtitle={t(`steps.${step}.subtitle`)}
				aside={
					<ButtonLink
						href={
							mailbox
								? `/inbox/${mailbox.id}`
								: "/inbox"
						}
						variant="ghost"
						size="sm"
					>
						✕ {t("close")}
					</ButtonLink>
				}
			/>
			<PageBody>
				<FormError
					messageKey={
						params.failed === "tooMany"
							? "connect.filter.tooMany"
							: params.failed
								? "common.genericError"
								: null
					}
				/>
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
					{step === "forward" && mailbox ? (
						<StepForward
							mailbox={mailbox}
							next={connectUrl({
								...here,
								confirmed: true,
							})}
							retry={connectUrl(here)}
						/>
					) : null}
					{step === "filter" && mailbox ? (
						<StepFilter
							mailbox={mailbox}
							account={params.account}
						/>
					) : null}
					{step === "verify" && mailbox ? (
						<StepVerify
							mailbox={mailbox}
							account={params.account}
							sentAt={sentAt}
							back={connectUrl({
								...here,
								confirmed: true,
							})}
						/>
					) : null}
					{step === "done" && mailbox ? (
						<StepDone
							mailbox={mailbox}
							account={params.account}
						/>
					) : null}
				</section>
			</PageBody>
		</>
	)
}
