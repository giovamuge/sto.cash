"use client"

import { useRef, useState } from "react"
import { useTranslations } from "next-intl"

import { AccountForm } from "@/app/(app)/payout-methods/account-form"
import { Button } from "@/components/ui/button"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { PayoutMethodKind } from "@/lib/payouts/method"

/**
 * The one thing about an account card that needs the browser: the switch
 * between reading it and editing it in place. The reading view is rendered
 * by the server and handed in as children, with the other actions.
 */
export function EditableAccount({
	account,
	kind,
	actions,
	children,
}: {
	account: PayoutAccount
	kind: PayoutMethodKind
	/** The actions that sit beside Edit: make default, remove. */
	actions: React.ReactNode
	children: React.ReactNode
}) {
	const t = useTranslations("payoutMethods")
	const common = useTranslations("common")
	const [editing, setEditing] = useState(false)
	const edit = useRef<HTMLButtonElement>(null)

	// The form takes focus as it opens; closing it replaces the form with the
	// card, so focus goes back to the button that opened it.
	function close() {
		setEditing(false)
		requestAnimationFrame(() => edit.current?.focus())
	}

	if (editing) {
		return (
			<div className="anim-reveal border-b-1.5 border-paper-300 bg-paper-100 p-4 last:border-b-0">
				<AccountForm
					kind={kind}
					account={account}
					onDone={close}
				/>
			</div>
		)
	}

	return (
		<div className="flex flex-col gap-3 border-b-1.5 border-paper-300 p-4 last:border-b-0">
			{children}

			<div className="flex flex-wrap items-center gap-2">
				<Button
					ref={edit}
					type="button"
					variant="outline"
					size="xs"
					aria-label={common("named", {
						label: t("edit"),
						name: account.displayName,
					})}
					onClick={() => setEditing(true)}
				>
					{t("edit")}
				</Button>
				{actions}
			</div>
		</div>
	)
}
