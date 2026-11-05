import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { removeSenderAction } from "@/app/(app)/inbox/actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { BankStatusBadge } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { Section } from "@/components/ui/section"
import {
	RowIcon,
	SectionNote,
	SectionRow,
} from "@/components/ui/section-parts"
import type { PayoutAccount } from "@/lib/api/payouts"
import type {
	ConnectedMailbox,
	NotificationSource,
} from "@/lib/api/types"
import { bankStatus } from "@/lib/mailboxes/bank-status"

/**
 * The accounts whose bank writes to this mailbox, each with where its mail
 * stands — and, below them, the senders no account uses, which can be
 * removed. Banks are never listed as such: what the owner links to a mailbox
 * is an account.
 */
export async function AccountsSection({
	mailbox,
	linked,
	unlinked,
}: {
	mailbox: ConnectedMailbox
	linked: readonly {
		account: PayoutAccount
		source: NotificationSource
	}[]
	unlinked: readonly NotificationSource[]
}) {
	const t = await getTranslations("email")
	const common = await getTranslations("common")

	return (
		<Section
			title={t("accountsTitle")}
			aside={
				<ButtonLink
					href="/payout-methods"
					variant="honey"
					size="xs"
				>
					+ {t("linkAccount")}
				</ButtonLink>
			}
		>
			{linked.length === 0 ? (
				<p className="p-4 text-meta text-ink-700">
					{t("noAccounts")}
				</p>
			) : (
				<ul>
					{linked.map(({ account, source }) => {
						const status = bankStatus(source, mailbox)
						return (
							<SectionRow
								as="li"
								key={account.id}
								className="flex flex-wrap items-center gap-3"
							>
								<RowIcon tone="violet">
									{account.displayName
										.slice(0, 1)
										.toUpperCase()}
								</RowIcon>
								<Link
									href={`/payout-methods/${account.id}`}
									className="min-w-0 flex-1 truncate text-title font-bold no-underline"
								>
									{account.displayName}
								</Link>
								<BankStatusBadge
									status={status}
									label={t(
										`accountStatus.${status}`,
									)}
								/>
							</SectionRow>
						)
					})}
				</ul>
			)}
			{unlinked.length > 0 ? (
				<SectionNote
					as="div"
					inset
					className="flex flex-col gap-2"
				>
					<p className="text-meta text-ink-700">
						{t("unlinkedHint")}
					</p>
					<ul className="flex flex-col gap-2">
						{unlinked.map((source) => (
							<li
								key={source.id}
								className="flex flex-wrap items-center gap-3"
							>
								<code className="min-w-0 flex-1 break-all font-mono text-meta">
									{source.senderPattern}
								</code>
								<ConfirmSubmit
									action={removeSenderAction}
									fields={{
										id: source.id,
										mailbox: mailbox.id,
									}}
									label={t("removeSender")}
									accessibleLabel={common("named", {
										label: t("removeSender"),
										name: source.senderPattern,
									})}
									confirm={t("removeSenderConfirm")}
									keep={t("keep")}
								/>
							</li>
						))}
					</ul>
				</SectionNote>
			) : null}
		</Section>
	)
}
