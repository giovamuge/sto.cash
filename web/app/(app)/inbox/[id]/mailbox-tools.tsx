import { getTranslations } from "next-intl/server"

import { resendProbeAction } from "@/app/(app)/inbox/connect/actions"
import { FilterInstructions } from "@/components/filter-instructions"
import { SubmitButton } from "@/components/submit-button"
import { Section } from "@/components/ui/section"
import { getMailboxFilter } from "@/lib/api/connected-mailboxes"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"
import { forwardingKindOf } from "@/lib/mailboxes/forwarding-kind"

/**
 * What the owner of a forwarding email can do about its filter: send the test
 * mail again, and get a generated rule for every bank on it. The rule is a
 * call of its own, which is why this streams in behind the rest of the page.
 */
export async function MailboxTools({
	mailbox,
	sources,
}: {
	mailbox: ConnectedMailbox
	/** The bank senders on this mailbox. */
	sources: readonly NotificationSource[]
}) {
	const t = await getTranslations("email")
	const kind = forwardingKindOf(mailbox)
	// Gmail takes the file from the download route, not pasted text.
	const filterText =
		sources.length > 0 && kind !== "Gmail"
			? await getMailboxFilter(mailbox.id).catch(() => null)
			: null

	return (
		<Section title={t("toolsTitle").toUpperCase()}>
			<div className="flex flex-col gap-5 p-4">
				<div className="flex flex-wrap items-center gap-3">
					<p className="min-w-0 flex-1 text-xs text-ink-700">
						{t("resendHint")}
					</p>
					<form action={resendProbeAction}>
						<input
							type="hidden"
							name="mailbox"
							value={mailbox.id}
						/>
						<SubmitButton variant="outline" size="sm">
							{t("resend")}
						</SubmitButton>
					</form>
				</div>
				<div className="flex flex-col gap-3 border-t-2 border-dashed border-paper-400 pt-4">
					<h3 className="micro-label">
						{t("generateTitle")}
					</h3>
					{sources.length === 0 ||
					!mailbox.ingestAddress ? (
						<p className="text-xs text-ink-700">
							{t("generateEmpty")}
						</p>
					) : (
						<>
							<p className="text-xs text-ink-700">
								{t("generateHint")}
							</p>
							<FilterInstructions
								kind={kind}
								ingestAddress={mailbox.ingestAddress}
								senders={sources.map(
									(source) => source.senderPattern,
								)}
								download={`/inbox/${mailbox.id}/filter`}
								text={filterText}
							/>
						</>
					)}
				</div>
			</div>
		</Section>
	)
}
