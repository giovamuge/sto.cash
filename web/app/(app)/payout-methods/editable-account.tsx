"use client"

import { useState } from "react"
import { useTranslations } from "next-intl"

import { MethodForm } from "@/app/(app)/payout-methods/method-form"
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
	const [editing, setEditing] = useState(false)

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
			{children}

			<div className="flex flex-wrap items-center gap-2">
				<Button
					type="button"
					variant="outline"
					size="xs"
					onClick={() => setEditing(true)}
				>
					{t("edit")}
				</Button>
				{actions}
			</div>
		</div>
	)
}
