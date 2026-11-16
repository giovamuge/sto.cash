import { getTranslations } from "next-intl/server"

import { resolveStep, stepsFor } from "@/lib/mailboxes/resolve-step"
import { connectUrl } from "@/lib/mailboxes/connect-url"
import { StepDone } from "@/app/(app)/inbox/connect/step-done"
import { StepEmail } from "@/app/(app)/inbox/connect/step-email"
import { StepFilter } from "@/app/(app)/inbox/connect/step-filter"
import { StepForward } from "@/app/(app)/inbox/connect/step-forward"
import { StepVerify } from "@/app/(app)/inbox/connect/step-verify"
import { MailSection } from "@/components/mail/parts"
import { cn } from "@/lib/cn"
import { FormError } from "@/components/ui/field"
import { PageBody, PageHeader } from "@/components/ui/page-header"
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
							.map((name, index, all) => {
								const done = index < current
								const active = index === current
								return (
									<li
										key={name}
										aria-current={
											active
												? "step"
												: undefined
										}
										className={cn(
											"flex gap-3.5 pb-1 pt-4",
											index < all.length - 1 &&
												"border-b-1.5 border-paper-300",
										)}
									>
										<span
											aria-hidden="true"
											className={cn(
												"flex h-7.5 w-7.5 shrink-0 items-center justify-center rounded-full border-2 border-ink text-meta font-bold",
												done && "bg-moss",
												active && "bg-honey",
												!done &&
													!active &&
													"bg-paper-50",
											)}
										>
											{done ? "✓" : index + 1}
										</span>
										<div className="min-w-0 flex-1 pb-3.5">
											<h2
												className={cn(
													"text-title font-bold",
													!active &&
														"text-ink-600",
												)}
											>
												{active
													? t(
															`steps.${name}.title`,
														)
													: t(
															`steps.${name}.label`,
														)}
											</h2>
											{active ? (
												<p className="text-meta text-ink-600">
													{t(
														`steps.${name}.subtitle`,
													)}
												</p>
											) : null}
											{active ? (
												<div className="mt-3">
													{step ===
													"email" ? (
														<StepEmail
															account={
																params.account
															}
															selfHosted={
																selfHosted
															}
														/>
													) : null}
													{step ===
														"forward" &&
													mailbox ? (
														<StepForward
															mailbox={
																mailbox
															}
															next={connectUrl(
																{
																	...here,
																	confirmed: true,
																},
															)}
															retry={connectUrl(
																here,
															)}
														/>
													) : null}
													{step ===
														"filter" &&
													mailbox ? (
														<StepFilter
															mailbox={
																mailbox
															}
															account={
																params.account
															}
														/>
													) : null}
													{step ===
														"verify" &&
													mailbox ? (
														<StepVerify
															mailbox={
																mailbox
															}
															account={
																params.account
															}
															sentAt={
																sentAt
															}
															back={connectUrl(
																{
																	...here,
																	confirmed: true,
																},
															)}
														/>
													) : null}
													{step ===
														"done" &&
													mailbox ? (
														<StepDone
															mailbox={
																mailbox
															}
															account={
																params.account
															}
														/>
													) : null}
												</div>
											) : null}
										</div>
									</li>
								)
							})}
					</ol>
				</MailSection>
			</PageBody>
		</>
	)
}
