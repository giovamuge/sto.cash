import { getTranslations } from "next-intl/server"

import { sendProbeAction } from "@/app/(app)/email/connect/actions"
import { FilterInstructions } from "@/components/filter-instructions"
import { SubmitButton } from "@/components/submit-button"
import { getMailboxFilter } from "@/lib/api/connected-mailboxes"
import { forwardingKindOf } from "@/lib/mailboxes/forwarding-kind"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"

/**
 * The one rule that makes the owner's mailbox forward these banks'
 * notifications — and nothing else — to sto.cash. Pressing "done" sends the
 * probe that should come back through it.
 */
export async function StepFilter({
	mailbox,
	sources,
}: {
	mailbox: ConnectedMailbox
	sources: readonly NotificationSource[]
}) {
	const t = await getTranslations("connect.filter")
	const kind = forwardingKindOf(mailbox)
	const text =
		kind === "Sieve" || kind === "Other"
			? await getMailboxFilter(mailbox.id).catch(() => null)
			: null

	return (
		<div className="flex flex-col gap-5 p-4 sm:p-6">
			<FilterInstructions
				kind={kind}
				ingestAddress={mailbox.ingestAddress ?? ""}
				senders={sources.map(
					(source) => source.senderPattern,
				)}
				download={`/email/${mailbox.id}/filter`}
				text={text}
			/>

			<form
				action={sendProbeAction}
				className="flex justify-end"
			>
				<input
					type="hidden"
					name="mailbox"
					value={mailbox.id}
				/>
				<SubmitButton>{t("done")} →</SubmitButton>
			</form>
		</div>
	)
}
