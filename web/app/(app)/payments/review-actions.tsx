import { getTranslations } from "next-intl/server"

import {
	confirmPaidAction,
	dismissReviewAction,
} from "@/app/(app)/payments/status-actions"
import { ActionForm, type RowAction } from "@/components/action-form"
import { SubmitButton } from "@/components/submit-button"

/**
 * The two things a person does with a payment the system would not settle on
 * its own: say it was paid ("Conferma pagato"), or send it back to waiting
 * ("Non è questo"). Used in the review queue and on the payment's own page.
 */
export async function ReviewActions({
	id,
	name,
}: {
	id: string
	/** What the payment is called, so each button in a column is named for its own row. */
	name: string
}) {
	const t = await getTranslations("payments")
	const common = await getTranslations("common")

	return (
		<div className="flex flex-wrap gap-2.5">
			<Action
				action={confirmPaidAction}
				id={id}
				label={t("review.confirm")}
				accessibleLabel={common("named", {
					label: t("review.confirm"),
					name,
				})}
				variant="success"
			/>
			<Action
				action={dismissReviewAction}
				id={id}
				label={t("review.dismiss")}
				accessibleLabel={common("named", {
					label: t("review.dismiss"),
					name,
				})}
				variant="outline"
			/>
		</div>
	)
}

function Action({
	action,
	id,
	label,
	accessibleLabel,
	variant,
}: {
	action: RowAction
	id: string
	label: string
	accessibleLabel: string
	variant: "success" | "outline"
}) {
	return (
		<ActionForm action={action}>
			<input type="hidden" name="id" value={id} />
			<SubmitButton
				variant={variant}
				size="sm"
				aria-label={accessibleLabel}
			>
				{label}
			</SubmitButton>
		</ActionForm>
	)
}
