import { getTranslations } from "next-intl/server"

import { sendProbeAction } from "@/app/(app)/banks/connect/actions"
import { SubmitButton } from "@/components/submit-button"
import { AutoRefresh } from "@/components/auto-refresh"
import { MailboxInbox } from "@/components/mailbox-inbox"
import { ButtonLink } from "@/components/ui/button"
import type { NotificationSource } from "@/lib/api/types"

/**
 * Waiting for the probe to come back through the filter. This proves the
 * whole path — filter, forwarding, delivery — with a message we sent, instead
 * of waiting days for the first real transfer to find out it was broken.
 */
export async function StepVerify({
	source,
}: {
	source: NotificationSource
}) {
	const t = await getTranslations("connect.verify")

	return (
		<div className="flex flex-col gap-5 p-4 sm:p-6">
			<div className="flex flex-col items-center gap-4 text-center">
				<span className="anim-blink text-3xl text-moss">
					●
				</span>
				<p className="max-w-[46ch] text-sm font-bold">
					{t("waiting")}
				</p>
				<p className="max-w-[46ch] text-xs text-ink-700">
					{t("hint")}
				</p>
				<AutoRefresh />
				<div className="flex flex-wrap justify-center gap-2">
					<ButtonLink
						href={`/banks/connect?source=${source.id}`}
						variant="ghost"
						size="sm"
					>
						← {t("backToFilter")}
					</ButtonLink>
					<form action={sendProbeAction}>
						<input
							type="hidden"
							name="source"
							value={source.id}
						/>
						<SubmitButton variant="outline" size="sm">
							{t("resend")}
						</SubmitButton>
					</form>
				</div>
			</div>

			{/* The probe shows up here the moment it arrives. */}
			<MailboxInbox
				mailbox={{
					id: source.connectedMailboxId,
					ingestAddress: null,
					forwardingConfirmationUrl: null,
				}}
			/>
		</div>
	)
}
