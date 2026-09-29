"use client"

import { useState } from "react"
import { useTranslations } from "next-intl"

import {
	deletePayoutMethodAction,
	setDefaultPayoutMethodAction,
} from "@/app/(app)/payout-methods/actions"
import { MethodForm } from "@/app/(app)/payout-methods/method-form"
import { Button, ButtonLink } from "@/components/ui/button"
import { MethodIcon } from "@/components/ui/method-icon"
import type { PayoutAccount } from "@/lib/api/payouts"
import { bankFromIban, formatIban } from "@/lib/banks/from-iban"
import { handleLink } from "@/lib/pay/links"
import { handleOf, primaryMethodOf } from "@/lib/payouts/method"

export type DetectionSummary = {
	/** Names of the senders that confirm money into this account. */
	connected: readonly string[]
	pending: number
}

/**
 * One account: what a payer will see, and the three things an owner does with
 * it — edit, make default, delete.
 *
 * Editing happens in place, in the same form used to add, so there is one way
 * to fill an IBAN in the whole console. Deleting asks once, inline, rather
 * than through a browser dialog that blocks the page.
 */
export function AccountCard({
	account,
	detection,
}: {
	account: PayoutAccount
	detection: DetectionSummary
}) {
	const t = useTranslations("payoutMethods")
	const [editing, setEditing] = useState(false)
	const [confirming, setConfirming] = useState(false)
	const kind = primaryMethodOf(account) ?? "iban"

	if (editing) {
		return (
			<div className="anim-reveal border-b border-paper-300 bg-paper-100 p-4 last:border-b-0">
				<MethodForm
					kind={kind}
					account={account}
					onDone={() => setEditing(false)}
				/>
			</div>
		)
	}

	return (
		<div className="flex flex-col gap-3 border-b border-paper-300 p-4 last:border-b-0">
			<div className="flex items-start gap-3">
				<MethodIcon kind={kind} />
				<div className="min-w-0 flex-1">
					<div className="flex flex-wrap items-center gap-2">
						<span className="text-[15px] font-bold">
							{account.displayName}
						</span>
						{account.isDefault ? (
							<span className="rounded-full border-2 border-ink bg-honey px-2 py-px text-[9px] font-bold">
								★ {t("default").toUpperCase()}
							</span>
						) : null}
					</div>
					<Summary account={account} />
				</div>
			</div>

			{kind === "iban" ? (
				<Detection
					accountId={account.id}
					detection={detection}
				/>
			) : null}

			<div className="flex flex-wrap items-center gap-2">
				<Button
					type="button"
					variant="outline"
					size="xs"
					onClick={() => setEditing(true)}
				>
					{t("edit")}
				</Button>
				{account.isDefault ? null : (
					<form action={setDefaultPayoutMethodAction}>
						<input
							type="hidden"
							name="id"
							value={account.id}
						/>
						<Button
							type="submit"
							variant="ghost"
							size="xs"
						>
							☆ {t("makeDefault")}
						</Button>
					</form>
				)}
				<span className="flex-1" />
				{confirming ? (
					<form
						action={deletePayoutMethodAction}
						className="anim-pop flex items-center gap-2"
					>
						<input
							type="hidden"
							name="id"
							value={account.id}
						/>
						<span className="text-[11px] font-bold">
							{t("removeConfirm")}
						</span>
						<Button
							type="button"
							variant="ghost"
							size="xs"
							onClick={() => setConfirming(false)}
						>
							{t("keep")}
						</Button>
						<Button
							type="submit"
							variant="danger"
							size="xs"
						>
							{t("remove")}
						</Button>
					</form>
				) : (
					<Button
						type="button"
						variant="ghost"
						size="xs"
						onClick={() => setConfirming(true)}
					>
						{t("remove")}
					</Button>
				)}
			</div>
		</div>
	)
}

function Summary({ account }: { account: PayoutAccount }) {
	const t = useTranslations("payoutMethods")

	if (account.iban) {
		const bank = bankFromIban(account.iban)
		return (
			<>
				<div className="mt-0.5 text-xs text-ink-700">
					{[bank?.name, account.holderName]
						.filter(Boolean)
						.join(" · ")}
				</div>
				<div className="mt-1 break-all font-mono text-[12px]">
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
			className="mt-1 block w-fit font-mono text-[12px]"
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
function Detection({
	accountId,
	detection,
}: {
	accountId: string
	detection: DetectionSummary
}) {
	const t = useTranslations("payoutMethods")

	if (detection.connected.length > 0) {
		return (
			<p className="rounded-xl border-2 border-moss bg-moss/10 px-3 py-2 text-[11px] font-bold text-moss">
				●{" "}
				{t("detection.on", {
					sources: detection.connected.join(", "),
				})}
			</p>
		)
	}

	return (
		<div className="flex flex-wrap items-center gap-2 rounded-xl border-2 border-dashed border-paper-400 bg-paper-200 px-3 py-2">
			<p className="flex-1 text-[11px] text-ink-700">
				{detection.pending > 0
					? t("detection.pending")
					: t("detection.off")}
			</p>
			<ButtonLink
				href={`/banks/connect?account=${accountId}`}
				variant="honey"
				size="xs"
			>
				{detection.pending > 0
					? t("detection.resume")
					: t("detection.enable")}{" "}
				→
			</ButtonLink>
		</div>
	)
}
