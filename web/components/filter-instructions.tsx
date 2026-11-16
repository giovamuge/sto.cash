import { getTranslations } from "next-intl/server"

import { CopyButton } from "@/components/copy-button"
import { ButtonLink } from "@/components/ui/button"
import type { ForwardingKind } from "@/lib/mailboxes/forwarding-kind"
import { CopyableValue } from "@/components/copyable-value"

const GMAIL_FILTERS =
	"https://mail.google.com/mail/u/0/#settings/filters"
const OUTLOOK_RULES =
	"https://outlook.live.com/mail/0/options/mail/rules"

/**
 * How to install a filter, in the owner's own mail provider's terms: a file
 * to import for Gmail, Outlook's rule editor walked through with the values
 * to paste, a script for Sieve, the criteria in words otherwise.
 *
 * Outlook gets two rules rather than one: its conditions are ANDed, so
 * "from the bank OR the sto.cash test" cannot be one rule there.
 */
export async function FilterInstructions({
	kind,
	ingestAddress,
	senders,
	download,
	text,
}: {
	kind: ForwardingKind
	ingestAddress: string
	senders: readonly string[]
	/** Where the Gmail file is served. */
	download: string
	/** The generated rule, for the kinds that show it as text. */
	text: string | null
}) {
	const t = await getTranslations("connect.filter")
	const common = await getTranslations("common")

	if (kind === "Gmail") {
		return (
			<ol className="flex list-decimal flex-col gap-3 pl-5 text-body">
				<li>
					{t("gmail.download")}{" "}
					<ButtonLink href={download} download size="xs">
						↓ {t("gmail.downloadButton")}
					</ButtonLink>
				</li>
				<li>
					{t("gmail.open")}{" "}
					<OpenButton
						href={GMAIL_FILTERS}
						label={t("gmail.openButton")}
					/>
				</li>
				<li>{t("gmail.import")}</li>
				<Privacy text={t("privacy")} />
			</ol>
		)
	}

	if (kind === "Outlook") {
		return (
			<ol className="flex list-decimal flex-col gap-3 pl-5 text-body">
				<li>
					{t("outlook.open")}{" "}
					<OpenButton
						href={OUTLOOK_RULES}
						label={t("outlook.openButton")}
					/>
				</li>
				<li>
					{t("outlook.senders")}
					<ul className="mt-2 flex flex-wrap gap-2">
						{senders.map((sender) => (
							<li key={sender}>
								<CopyableValue
									value={sender}
									copy={common("copy")}
									copied={common("copied")}
									accessibleLabel={common(
										"copyNamed",
										{
											name: sender,
										},
									)}
								/>
							</li>
						))}
					</ul>
				</li>
				<li>
					{t("outlook.forward")}
					<div className="mt-2">
						<CopyableValue
							value={ingestAddress}
							copy={common("copy")}
							copied={common("copied")}
							accessibleLabel={common("copyNamed", {
								name: ingestAddress,
							})}
						/>
					</div>
				</li>
				<li>
					{t("outlook.marker")}
					<div className="mt-2">
						<CopyableValue
							value="[StoCash-Verify]"
							copy={common("copy")}
							copied={common("copied")}
							accessibleLabel={common("copyNamed", {
								name: "[StoCash-Verify]",
							})}
						/>
					</div>
				</li>
				<Privacy text={t("privacy")} />
			</ol>
		)
	}

	return (
		<div className="flex flex-col gap-3">
			<p className="text-body">
				{t(kind === "Sieve" ? "sieve" : "manualRule")}
			</p>
			{text ? (
				<div className="overflow-hidden rounded-tile border-2 border-ink bg-ink">
					<div className="flex justify-end border-b-2 border-paper-100 p-2">
						<CopyButton
							value={text}
							label={common("copy")}
							copiedLabel={common("copied")}
							accessibleLabel={common("copyNamed", {
								name: t("ruleName"),
							})}
							variant="honey"
							size="xs"
						/>
					</div>
					<pre className="max-h-64 overflow-auto whitespace-pre-wrap p-3 font-mono text-meta leading-relaxed text-paper-200">
						{text}
					</pre>
				</div>
			) : null}
			<p className="rounded-tile bg-paper-200 px-3 py-2 text-meta text-ink-700">
				🔒 {t("privacy")}
			</p>
		</div>
	)
}

function OpenButton({
	href,
	label,
}: {
	href: string
	label: string
}) {
	return (
		<ButtonLink
			href={href}
			target="_blank"
			rel="noopener noreferrer"
			variant="outline"
			size="xs"
		>
			{label} ↗
		</ButtonLink>
	)
}

function Privacy({ text }: { text: string }) {
	return (
		<li className="list-none rounded-tile bg-paper-200 px-3 py-2 text-meta text-ink-700">
			🔒 {text}
		</li>
	)
}
