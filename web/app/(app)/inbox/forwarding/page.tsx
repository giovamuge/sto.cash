import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { CopyButton } from "@/components/copy-button"
import {
	MailPart,
	MailRowLink,
	MailSection,
	underlineLink,
} from "@/components/mail/parts"
import { ConnectionStateBadge } from "@/components/ui/badge"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { RowIcon } from "@/components/ui/section-parts"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { forwardingKindOf } from "@/lib/mailboxes/forwarding-kind"

/**
 * The address the owner's mail forwards to, and the emails connected to it.
 * Each connected email has an address of its own (the unit is the mailbox, so
 * the address says whose a message is); one connected through Google directly
 * forwards nothing and has none.
 */
export default async function ForwardingPage() {
	const t = await getTranslations("forwarding")
	const tMail = await getTranslations("email")
	const common = await getTranslations("common")
	const mailboxes = await listConnectedMailboxes()
	const addressed = mailboxes.filter(
		(mailbox) => mailbox.ingestAddress,
	)

	return (
		<>
			<PageHeader
				title={t("title")}
				back={{ href: "/inbox", label: t("back") }}
			/>

			<PageBody width="narrow">
				<MailSection className="px-5 pb-4 pt-5">
					{addressed.map((mailbox, index) => (
						<div
							key={mailbox.id}
							className={index > 0 ? "mt-5" : undefined}
						>
							<div className="flex flex-wrap items-center gap-x-4.5 gap-y-3.5">
								<svg
									viewBox="0 0 48 48"
									width="44"
									height="44"
									aria-hidden="true"
									className="shrink-0"
								>
									<rect
										x="5"
										y="10"
										width="38"
										height="28"
										rx="6"
										className="fill-violet stroke-ink"
										strokeWidth="3"
									/>
									<path
										d="M8 14 L24 26 L40 14"
										className="fill-none stroke-ink"
										strokeWidth="3"
										strokeLinejoin="round"
										strokeLinecap="round"
									/>
									<circle
										cx="38"
										cy="36"
										r="8"
										className="fill-honey stroke-ink"
										strokeWidth="3"
									/>
									<path
										d="M34.5 36 H41 M38.5 33 L41.5 36 L38.5 39"
										className="fill-none stroke-ink"
										strokeWidth="2.5"
										strokeLinecap="round"
										strokeLinejoin="round"
									/>
								</svg>
								<div className="min-w-0 flex-1 basis-60">
									<p className="text-meta text-ink-600">
										{addressed.length > 1
											? t("addressFor", {
													address:
														mailbox.address,
												})
											: t("address")}
									</p>
									<code className="block break-all font-mono text-display-xs font-bold tracking-title">
										{mailbox.ingestAddress}
									</code>
								</div>
								<CopyButton
									value={
										mailbox.ingestAddress ?? ""
									}
									label={t("copy")}
									copiedLabel={common("copied")}
									accessibleLabel={common(
										"copyNamed",
										{
											name:
												mailbox.ingestAddress ??
												"",
										},
									)}
									variant="honey"
									size="default"
								/>
							</div>
						</div>
					))}
					{addressed.length > 0 ? (
						<p className="mt-2.5 max-w-[64ch] text-meta text-ink-700">
							{t("note")}
						</p>
					) : null}

					<MailPart
						rule={addressed.length > 0}
						className={
							addressed.length > 0
								? "mt-4 flex flex-wrap items-baseline justify-between gap-3 pb-2 pt-5.5"
								: "flex flex-wrap items-baseline justify-between gap-3 pb-2"
						}
					>
						<h2 className="text-title font-bold">
							{t("connected")}
						</h2>
						<Link
							href="/inbox/connect"
							className={underlineLink}
						>
							+ {t("add")}
						</Link>
					</MailPart>
					{mailboxes.length === 0 ? (
						<p className="border-t-1.5 border-paper-300 py-3 text-meta text-ink-600">
							{t("none")}
						</p>
					) : (
						<ul>
							{mailboxes.map((mailbox) => (
								<li key={mailbox.id}>
									<MailRowLink
										href={`/inbox/${mailbox.id}`}
										className="py-2.5"
									>
										<RowIcon tone="honey">
											{mailbox.address
												.slice(0, 1)
												.toUpperCase()}
										</RowIcon>
										<span className="min-w-0 flex-1">
											<span className="block truncate font-bold">
												{mailbox.address}
											</span>
											<span className="block text-xs text-ink-600">
												{mailbox.method ===
												"Direct"
													? tMail("direct")
													: tMail(
															`provider.${forwardingKindOf(mailbox)}`,
														)}
											</span>
										</span>
										<ConnectionStateBadge
											state={mailbox.state}
											label={tMail(
												`state.${mailbox.state}`,
											)}
										/>
										<span
											aria-hidden="true"
											className="font-bold text-ink-600"
										>
											›
										</span>
									</MailRowLink>
								</li>
							))}
						</ul>
					)}

					<MailPart className="mt-3.5 grid gap-x-7 gap-y-3.5 pt-4 text-meta sm:grid-cols-2">
						<div>
							<p className="font-bold">
								{t("step1Title")}
							</p>
							<p className="text-ink-600">
								{t("step1")}
							</p>
						</div>
						<div>
							<p className="font-bold">
								{t("step2Title")}
							</p>
							<p className="text-ink-600">
								{t("step2")}{" "}
								<Link
									href="/payout-methods"
									className={underlineLink}
								>
									{t("toAccounts")}
								</Link>
							</p>
						</div>
					</MailPart>
				</MailSection>
			</PageBody>
		</>
	)
}
