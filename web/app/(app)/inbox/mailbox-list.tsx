import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { underlineLink } from "@/components/mail/parts"
import { StatusLabel } from "@/components/ui/badge"
import type { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { connectUrl } from "@/lib/mailboxes/connect-url"

export type Mailbox = Awaited<
	ReturnType<typeof listConnectedMailboxes>
>[number]

/** The addresses mail is forwarded to, each with its state and its page. */
export async function MailboxList({
	mailboxes,
}: {
	mailboxes: readonly Mailbox[]
}) {
	const t = await getTranslations("inboxPage")
	const tMailbox = await getTranslations("email")

	return (
		<ul>
			{mailboxes.map((mailbox) => (
				<li
					key={mailbox.id}
					className="flex flex-wrap items-center gap-x-4 gap-y-1.5 border-b-1.5 border-paper-300 py-3 last:border-b-0"
				>
					<span className="min-w-0 flex-1 basis-56">
						<span className="block break-all font-mono text-body font-bold">
							{mailbox.ingestAddress ?? mailbox.address}
						</span>
						<StatusLabel
							tone={
								mailbox.state === "Connected"
									? "paid"
									: mailbox.state === "Pending"
										? "pending"
										: "closed"
							}
							className="text-xs font-semibold text-ink-700"
						>
							{mailboxes.length > 1
								? `${mailbox.address} · `
								: null}
							{tMailbox(`state.${mailbox.state}`)}
						</StatusLabel>
					</span>
					<span className="flex shrink-0 gap-x-4">
						{mailbox.method === "Forwarding" &&
						mailbox.state === "Pending" ? (
							<Link
								href={connectUrl({
									mailbox: mailbox.id,
								})}
								className={underlineLink}
								aria-label={tMailbox("resumeFor", {
									address: mailbox.address,
								})}
							>
								{tMailbox("resume")} ›
							</Link>
						) : null}
						<Link
							href={`/inbox/${mailbox.id}`}
							className={underlineLink}
							aria-label={t("manageFor", {
								address: mailbox.address,
							})}
						>
							{t("manage")} ›
						</Link>
					</span>
				</li>
			))}
		</ul>
	)
}
