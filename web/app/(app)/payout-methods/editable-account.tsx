"use client"

import { useRef, useState } from "react"
import { useTranslations } from "next-intl"

import { AccountForm } from "@/app/(app)/payout-methods/account-form"
import { Button } from "@/components/ui/button"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { PayoutMethodKind } from "@/lib/payouts/method"

/**
 * The design's "Dati del conto" block: a title with a "Modifica" link, then
 * the account's facts. Editing swaps the facts for the form in place; the
 * facts are rendered by the server and handed in as children.
 */
export function EditableAccount({
	account,
	kind,
	children,
}: {
	account: PayoutAccount
	kind: PayoutMethodKind
	children: React.ReactNode
}) {
	const t = useTranslations("account")
	const common = useTranslations("common")
	const [editing, setEditing] = useState(false)
	const edit = useRef<HTMLButtonElement>(null)

	// The form takes focus as it opens; closing it replaces the form with the
	// facts, so focus goes back to the button that opened it.
	function close() {
		setEditing(false)
		requestAnimationFrame(() => edit.current?.focus())
	}

	return (
		<div>
			<div className="flex items-center justify-between gap-3 pb-1.5 pt-3.5">
				<h2 className="text-title font-bold">{t("data")}</h2>
				{editing ? null : (
					<Button
						ref={edit}
						type="button"
						variant="ghost"
						size="xs"
						aria-label={common("named", {
							label: t("edit"),
							name: account.displayName,
						})}
						onClick={() => setEditing(true)}
					>
						{t("edit")}
					</Button>
				)}
			</div>
			{editing ? (
				<div className="anim-reveal border-t-1.5 border-paper-300 py-3.5">
					<AccountForm
						kind={kind}
						account={account}
						onDone={close}
						onCancel={close}
					/>
				</div>
			) : (
				children
			)}
		</div>
	)
}
