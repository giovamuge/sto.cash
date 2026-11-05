import { getTranslations } from "next-intl/server"

import { resendProbeAction } from "@/app/(app)/inbox/connect/actions"
import { AutoRefresh } from "@/components/auto-refresh"
import { MailboxInbox } from "@/components/mailbox-inbox"
import { SubmitButton } from "@/components/submit-button"
import { ButtonLink } from "@/components/ui/button"
import { hasElapsed } from "@/lib/age"
import type { ConnectedMailbox } from "@/lib/api/types"

/** How long a probe usually takes, after which the likely causes are shown. */
const PATIENCE_MS = 2 * 60 * 1000

/**
 * Waiting for the probe to land in the sto.cash inbox below. This proves the
 * whole path — forwarding, filter, delivery — with a message we sent, instead
 * of waiting days for the first real transfer to find out it was broken.
 *
 * Past a couple of minutes the three causes that account for nearly every
 * probe that never came back are listed, most likely first. Nothing turns
 * into an error by itself: a slow provider is still a working one.
 */
export async function StepVerify({
	mailbox,
	account,
	sentAt,
	back,
}: {
	mailbox: ConnectedMailbox
	account?: string
	/** When the probe went out, as epoch milliseconds. */
	sentAt: number
	back: string
}) {
	const t = await getTranslations("connect.verify")
	const late = hasElapsed(sentAt, PATIENCE_MS)
	const causes =
		mailbox.provider === "Gmail"
			? (["filter", "rule", "forwarding", "spam"] as const)
			: (["filter", "rule", "spam"] as const)

	return (
		<div className="flex flex-col gap-5 p-4 sm:p-6">
			<div className="flex flex-col items-center gap-4 text-center">
				<span className="anim-blink text-display text-moss-700">
					●
				</span>
				<p className="max-w-[46ch] text-body font-bold">
					{t("waiting")}
				</p>
				<AutoRefresh />
			</div>

			{late ? (
				<div
					role="status"
					className="flex flex-col gap-2 rounded-tile border-2 border-ink bg-honey p-4"
				>
					<p className="text-body font-bold">{t("late")}</p>
					<ol className="flex list-decimal flex-col gap-1 pl-5 text-meta">
						{causes.map((cause) => (
							<li key={cause}>
								{t(`causes.${cause}`)}
							</li>
						))}
					</ol>
				</div>
			) : (
				<p className="text-center text-meta text-ink-700">
					{t("hint")}
				</p>
			)}

			<div className="flex flex-wrap justify-center gap-2">
				<ButtonLink href={back} variant="ghost" size="sm">
					← {t("backToFilter")}
				</ButtonLink>
				<form action={resendProbeAction}>
					<input
						type="hidden"
						name="mailbox"
						value={mailbox.id}
					/>
					{/* Kept when a resend is refused, so the wait goes on. */}
					<input
						type="hidden"
						name="probe"
						value={sentAt}
					/>
					{account ? (
						<input
							type="hidden"
							name="account"
							value={account}
						/>
					) : null}
					<SubmitButton variant="outline" size="sm">
						{t("resend")}
					</SubmitButton>
				</form>
			</div>

			{/* The probe shows up here the moment it arrives. */}
			<MailboxInbox mailbox={mailbox} />
		</div>
	)
}
