import { getTranslations } from "next-intl/server"

import { resolveStep, stepsFor } from "@/lib/mailboxes/resolve-step"
import { connectUrl } from "@/lib/mailboxes/connect-url"
import { StepDone } from "@/app/(app)/inbox/connect/step-done"
import { StepEmail } from "@/app/(app)/inbox/connect/step-email"
import { StepFilter } from "@/app/(app)/inbox/connect/step-filter"
import { StepForward } from "@/app/(app)/inbox/connect/step-forward"
import { StepVerify } from "@/app/(app)/inbox/connect/step-verify"
import { MailSection } from "@/components/mail/parts"
import { FormError } from "@/components/ui/field"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { getConnectedMailbox } from "@/lib/api/connected-mailboxes"
import { getIngestionStatus } from "@/lib/api/ingestion"
import { StepRow } from "@/app/(app)/inbox/connect/step-row"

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

	const account = params.account
	const confirmed = connectUrl({ ...here, confirmed: true })
	const content = !mailbox ? (
		<StepEmail account={account} selfHosted={selfHosted} />
	) : step === "forward" ? (
		<StepForward
			mailbox={mailbox}
			next={confirmed}
			retry={connectUrl(here)}
		/>
	) : step === "filter" ? (
		<StepFilter mailbox={mailbox} account={account} />
	) : step === "verify" ? (
		<StepVerify
			mailbox={mailbox}
			account={account}
			sentAt={sentAt}
			back={confirmed}
		/>
	) : (
		<StepDone mailbox={mailbox} account={account} />
	)

	return (
		<>
			<PageHeader
				title={t("title")}
				back={{
					href: mailbox ? `/inbox/${mailbox.id}` : "/inbox",
					label: mailbox ? mailbox.address : t("back"),
				}}
			/>
			<PageBody width="narrow">
				<FormError
					messageKey={
						params.failed === "tooMany"
							? "connect.filter.tooMany"
							: params.failed
								? "common.genericError"
								: null
					}
				/>
				<MailSection className="px-5.5 pb-5 pt-2">
					<ol>
						{[...steps, "done" as const]
							.filter(
								(name) =>
									name !== "done" ||
									step === "done",
							)
							.map((name, index, all) => (
								<StepRow
									key={name}
									name={name}
									index={index}
									done={index < current}
									active={index === current}
									last={index === all.length - 1}
								>
									{content}
								</StepRow>
							))}
					</ol>
				</MailSection>
			</PageBody>
		</>
	)
}
