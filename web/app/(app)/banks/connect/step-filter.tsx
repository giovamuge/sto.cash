import { getTranslations } from "next-intl/server"

import { sendProbeAction } from "@/app/(app)/banks/connect/actions"
import { SubmitButton } from "@/components/submit-button"
import { CopyButton } from "@/components/copy-button"
import { ButtonLink } from "@/components/ui/button"
import { getSourceFilter } from "@/lib/api/notification-sources"
import type { NotificationSource } from "@/lib/api/types"

const GMAIL_FILTERS =
	"https://mail.google.com/mail/u/0/#settings/filters"

/**
 * The rule that makes the user's own mailbox forward only this bank's
 * notifications — and nothing else — to StoCash. For Gmail it is a file to
 * import; for Sieve a script to paste; otherwise the criteria in words.
 * Pressing "done" sends the probe that should come back through it.
 */
export async function StepFilter({
	source,
}: {
	source: NotificationSource
}) {
	const t = await getTranslations("connect.filter")
	const common = await getTranslations("common")
	const gmail = source.filterFormat === "Gmail"
	const filter = gmail
		? null
		: await getSourceFilter(source.id).catch(() => null)

	return (
		<div className="flex flex-col gap-5 p-4 sm:p-6">
			{gmail ? (
				<ol className="flex list-decimal flex-col gap-3 pl-5 text-sm">
					<li>
						{t("gmail.download")}{" "}
						<ButtonLink
							href={`/banks/${source.id}/filter`}
							download
							size="xs"
						>
							↓ {t("gmail.downloadButton")}
						</ButtonLink>
					</li>
					<li>
						{t("gmail.open")}{" "}
						<ButtonLink
							href={GMAIL_FILTERS}
							target="_blank"
							rel="noopener noreferrer"
							variant="outline"
							size="xs"
						>
							{t("gmail.openButton")} ↗
						</ButtonLink>
					</li>
					<li>{t("gmail.import")}</li>
				</ol>
			) : (
				<>
					<p className="text-sm">
						{t(
							source.filterFormat === "Sieve"
								? "sieve"
								: "manual",
						)}
					</p>
					{filter ? (
						<div className="overflow-hidden rounded-tile border-2 border-ink bg-ink">
							<div className="flex justify-end border-b-2 border-paper-100 p-2">
								<CopyButton
									value={filter}
									label={common("copy")}
									copiedLabel={common("copied")}
									variant="honey"
									size="xs"
								/>
							</div>
							<pre className="max-h-64 overflow-auto p-3 font-mono text-xs leading-relaxed text-paper-200">
								{filter}
							</pre>
						</div>
					) : null}
				</>
			)}

			<p className="rounded-xl bg-paper-200 px-3 py-2 text-xs text-ink-700">
				🔒 {t("privacy")}
			</p>

			<form
				action={sendProbeAction}
				className="flex justify-end"
			>
				<input
					type="hidden"
					name="source"
					value={source.id}
				/>
				<SubmitButton>{t("done")} →</SubmitButton>
			</form>
		</div>
	)
}
