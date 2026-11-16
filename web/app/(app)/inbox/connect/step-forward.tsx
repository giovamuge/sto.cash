import { getTranslations } from "next-intl/server"

import { AutoRefresh } from "@/components/auto-refresh"
import { CopyButton } from "@/components/copy-button"
import { ButtonLink } from "@/components/ui/button"
import { Disclosure } from "@/components/ui/disclosure"
import type { ConnectedMailbox } from "@/lib/api/types"
import { AddressCard } from "@/components/ui/address-card"
import { NoteBox } from "@/components/ui/section-parts"

const GMAIL_FORWARDING =
	"https://mail.google.com/mail/u/0/#settings/fwdandpop"

/**
 * Google's own gate: Gmail forwards nothing to an address until the address
 * has proved it receives mail. Once per email, however many banks follow. Google sends it a confirmation link (a code, in
 * its older format); StoCash intercepts it on this mailbox's address and shows
 * it here, so the user confirms without ever needing access to that inbox.
 *
 * Going on is always allowed, arrived or not: the user may have confirmed
 * from somewhere else, and nothing here is the proof anyway. The probe at the
 * end is — it only comes back if Google forwards through the filter.
 */
export async function StepForward({
	mailbox,
	next,
	retry,
}: {
	mailbox: ConnectedMailbox
	next: string
	/** This same step, to look again for Google's message. */
	retry: string
}) {
	const t = await getTranslations("connect.forward")
	const common = await getTranslations("common")
	const code = mailbox.forwardingConfirmationCode
	const link = mailbox.forwardingConfirmationUrl

	return (
		<div className="flex flex-col gap-5">
			<ol className="flex list-decimal flex-col gap-3 pl-5 text-body">
				<li>
					{t("openSettings")}{" "}
					<ButtonLink
						href={GMAIL_FORWARDING}
						target="_blank"
						rel="noopener noreferrer"
						variant="outline"
						size="xs"
					>
						{t("openGmail")} ↗
					</ButtonLink>
				</li>
				<li>
					{t("addAddress")}
					<AddressCard
						value={mailbox.ingestAddress ?? ""}
						copy={common("copy")}
						copied={common("copied")}
						accessibleLabel={common("copyNamed", {
							name: mailbox.ingestAddress ?? "",
						})}
						className="mt-2"
					/>
				</li>
				<li>{t("waitCode")}</li>
			</ol>

			{code || link ? (
				<div className="anim-pop flex flex-col items-center gap-3 rounded-tile border-2 border-ink bg-honey p-4 text-center">
					<span className="micro-label">
						{t("codeArrived")}
					</span>
					{link ? (
						<>
							<ButtonLink
								href={link}
								target="_blank"
								rel="noopener noreferrer"
								variant="outline"
							>
								{t("confirmLink")} ↗
							</ButtonLink>
							<p className="max-w-[48ch] text-meta">
								{t("confirmHint")}
							</p>
						</>
					) : null}
					{code ? (
						<>
							<div className="flex items-center gap-3">
								<code className="font-mono text-display font-bold tracking-label">
									{code}
								</code>
								<CopyButton
									value={code}
									label={common("copy")}
									copiedLabel={common("copied")}
									accessibleLabel={common(
										"copyNamed",
										{
											name: t("codeArrived"),
										},
									)}
									size="sm"
								/>
							</div>
							<p className="max-w-[48ch] text-meta">
								{t("pasteCode")}
							</p>
						</>
					) : null}
					<p className="max-w-[48ch] rounded-tile bg-paper-50 px-3 py-2 text-meta font-bold">
						⚠ {t("doNotForwardAll")}
					</p>
					<ConfirmForwarding
						next={next}
						label={t("done")}
					/>
				</div>
			) : (
				<div className="flex flex-col gap-3">
					{mailbox.forwardingBlocked ? (
						<div className="flex flex-col gap-3 rounded-tile border-2 border-ember-600 bg-ember-600/10 p-3">
							<p className="text-meta font-bold text-ember-600">
								{t("blocked")}
							</p>
							<div className="flex flex-wrap gap-2">
								<ButtonLink
									href={retry}
									variant="outline"
									size="xs"
								>
									{t("retry")}
								</ButtonLink>
								<ButtonLink
									href="/inbox/connect"
									variant="outline"
									size="xs"
								>
									{t("otherEmail")}
								</ButtonLink>
							</div>
						</div>
					) : (
						<NoteBox className="flex items-center gap-3 p-4">
							<span className="anim-blink text-moss-700">
								●
							</span>
							<p className="text-meta text-ink-700">
								{t("waiting")}
							</p>
							<AutoRefresh />
						</NoteBox>
					)}
					<ConfirmForwarding
						next={next}
						label={t("alreadyConfirmed")}
					/>
				</div>
			)}

			{/* Google's message is the only one this step is about, and it is
			    shown above the moment it arrives; everything else the
			    address received is one tap away, not in the way. */}
			<ButtonLink
				href={`/inbox/${mailbox.id}`}
				variant="ghost"
				size="sm"
				className="self-start"
			>
				{t("seeInbox")} →
			</ButtonLink>
		</div>
	)
}

/**
 * Going on is the owner's word that Google's confirmation is done: nothing
 * on sto.cash's side can see it. So the button says what it declares, and
 * whose the responsibility is, before it is pressed — in one sentence each,
 * with the full wording a tap away — and it is the primary action of the
 * step, because it is the way forward.
 */
async function ConfirmForwarding({
	next,
	label,
}: {
	next: string
	label: string
}) {
	const t = await getTranslations("connect.forward")

	return (
		<div className="flex flex-col items-start gap-3 border-t-2 border-ink pt-3 text-left">
			<p className="text-meta">{t("declare.short")}</p>
			<ButtonLink href={next} size="lg">
				{label} →
			</ButtonLink>
			<Disclosure
				title={
					<span className="text-meta">
						{t("declare.title")}
					</span>
				}
				className="w-full"
			>
				<div className="flex flex-col gap-2 pb-2">
					<p className="text-meta">{t("declare.what")}</p>
					<p className="text-meta">
						{t("declare.responsibility")}
					</p>
					<p className="text-meta text-ink-700">
						{t("provenLater")}
					</p>
				</div>
			</Disclosure>
		</div>
	)
}
