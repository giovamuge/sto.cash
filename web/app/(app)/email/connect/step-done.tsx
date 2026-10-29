import { getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"
import type { ConnectedMailbox } from "@/lib/api/types"

/**
 * The email is connected. What is still open — each bank's first real
 * notification — is shown on the email's page, where it will turn up.
 */
export async function StepDone({
	mailbox,
}: {
	mailbox: ConnectedMailbox
}) {
	const t = await getTranslations("connect.done")

	return (
		<div className="flex flex-col items-center gap-4 p-6 text-center">
			<span className="anim-pop flex h-16 w-16 items-center justify-center rounded-full border-3 border-ink bg-moss text-2xl text-paper-50">
				✓
			</span>
			<p className="max-w-[46ch] text-sm font-bold">
				{t("message", { address: mailbox.address })}
			</p>
			<p className="max-w-[46ch] text-xs text-ink-700">
				{t("firstNotification")}
			</p>
			<div className="flex flex-wrap justify-center gap-2">
				<ButtonLink href={`/email/${mailbox.id}`}>
					{t("openInbox")} →
				</ButtonLink>
				<ButtonLink href="/payments/new" variant="outline">
					{t("newRequest")}
				</ButtonLink>
			</div>
		</div>
	)
}
