import { ActionForm } from "@/components/action-form"
import Link from "next/link"
import { getTranslations } from "next-intl/server"

import {
	deletePayoutAccountAction,
	setDefaultPayoutAccountAction,
} from "@/app/(app)/payout-methods/actions"
import { EditableAccount } from "@/app/(app)/payout-methods/editable-account"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { SubmitButton } from "@/components/submit-button"
import { ButtonLink } from "@/components/ui/button"
import { MethodIcon } from "@/components/ui/method-icon"
import { Tag } from "@/components/ui/pill"
import type { PayoutAccount } from "@/lib/api/payouts"
import { bankFromIban } from "@/lib/banks/from-iban"
import { formatIban } from "@/lib/banks/iban"
import type { BankStatus } from "@/lib/mailboxes/bank-status"
import { handleLink } from "@/lib/pay/links"
import {
	displayKindOf,
	handleOf,
	primaryMethodOf,
} from "@/lib/payouts/method"
import { StatusLabel } from "@/components/ui/badge"
import { NoteBox } from "@/components/ui/section-parts"

/**
 * Whether payments into the account are noticed on their own: null when
 * nothing watches it, otherwise where its bank's mail stands.
 */
export type DetectionSummary = BankStatus | null

/**
 * One account: what a payer will see, and the three things an owner does with
 * it — edit, make default, delete.
 *
 * Everything here renders on the server; only the switch into the edit form
 * is a client component (EditableAccount), so the bank register behind the
 * account's name stays out of the browser. Editing happens in place, in the
 * same form used to add, so there is one way to fill an IBAN in the whole
 * console. Deleting asks once, inline, rather than through a browser dialog
 * that blocks the page.
 */
export async function AccountCard({
	account,
	detection,
}: {
	account: PayoutAccount
	detection: DetectionSummary
}) {
	const t = await getTranslations("payoutMethods")
	const common = await getTranslations("common")
	const kind = displayKindOf(account)

	return (
		<EditableAccount
			account={account}
			kind={kind}
			actions={
				<>
					{account.isDefault ? null : (
						<ActionForm
							action={setDefaultPayoutAccountAction}
						>
							<input
								type="hidden"
								name="id"
								value={account.id}
							/>
							<SubmitButton
								variant="ghost"
								size="xs"
								aria-label={common("named", {
									label: t("makeDefault"),
									name: account.displayName,
								})}
							>
								☆ {t("makeDefault")}
							</SubmitButton>
						</ActionForm>
					)}
					<span className="flex-1" />
					<ConfirmSubmit
						action={deletePayoutAccountAction}
						fields={{ id: account.id }}
						label={t("remove")}
						accessibleLabel={common("named", {
							label: t("remove"),
							name: account.displayName,
						})}
						confirm={t("removeConfirm")}
						keep={t("keep")}
						size="xs"
					/>
				</>
			}
		>
			<div className="flex items-start gap-3">
				<MethodIcon
					kind={kind}
					className="h-8.5 w-8.5 rounded-row text-meta"
				/>
				<div className="min-w-0 flex-1">
					<div className="flex flex-wrap items-center gap-2">
						<span className="text-lead font-bold tracking-title">
							{account.displayName}
						</span>
						{account.isDefault ? (
							<Tag>★ {t("default")}</Tag>
						) : null}
					</div>
					<Summary account={account} />
				</div>
			</div>

			<Detection accountId={account.id} detection={detection} />
		</EditableAccount>
	)
}

async function Summary({ account }: { account: PayoutAccount }) {
	const t = await getTranslations("payoutMethods")

	if (account.iban) {
		const bank = bankFromIban(account.iban)
		return (
			<>
				<div className="mt-0.5 text-meta text-ink-600">
					{[bank?.name, account.holderName]
						.filter(Boolean)
						.join(" · ")}
				</div>
				<div className="mt-1 break-all font-mono text-meta font-bold">
					{formatIban(account.iban)}
				</div>
			</>
		)
	}

	const kind = primaryMethodOf(account)
	const handle = handleOf(account)
	if (!handle || !kind || kind === "iban") {
		return null
	}

	return (
		<a
			href={handleLink(kind, handle)}
			target="_blank"
			rel="noreferrer noopener"
			className="mt-1 block w-fit font-mono text-meta font-bold underline decoration-2 underline-offset-4"
			title={t("openLink")}
		>
			{handleLink(kind, handle).replace(
				/^https:\/\/(www\.)?/,
				"",
			)}{" "}
			↗
		</a>
	)
}

/**
 * Whether money arriving here is noticed on its own. An account with no
 * watched sender collects payments that never reconcile, and this is the one
 * place that says so next to the account it concerns.
 */
async function Detection({
	accountId,
	detection,
}: {
	accountId: string
	detection: DetectionSummary
}) {
	const t = await getTranslations("payoutMethods")
	const href = `/payout-methods/${accountId}`

	if (detection === "receiving" || detection === "waiting") {
		return (
			<Link
				href={href}
				className="flex items-center justify-between gap-3 rounded-tile border-2 border-ink bg-paper-100 px-3 py-2 text-meta font-bold no-underline hover:bg-paper-200"
			>
				<StatusLabel
					tone={detection === "receiving" ? "paid" : "pending"}
				>
					{t(`detection.${detection}`)}
				</StatusLabel>
				<span aria-hidden="true">›</span>
			</Link>
		)
	}

	return (
		<NoteBox className="flex flex-wrap items-center gap-2 bg-paper-100 px-3 py-2">
			<p className="flex-1 text-meta text-ink-700">
				{detection
					? t(`detection.${detection}`)
					: t("detection.off")}
			</p>
			<ButtonLink href={href} variant="honey" size="xs">
				{detection
					? t("detection.resume")
					: t("detection.enable")}{" "}
				→
			</ButtonLink>
		</NoteBox>
	)
}
