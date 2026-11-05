import { ActionForm, type RowAction } from "@/components/action-form"
import { getTranslations } from "next-intl/server"

import {
	confirmPaidAction,
	dismissReviewAction,
} from "@/app/(app)/payments/actions"
import { SubmitButton } from "@/components/submit-button"

/**
 * The two things a person does with a payment the system would not settle on
 * its own: say it was paid, or send it back to waiting.
 *
 * - `row`: on a ledger line, small, the affirmative last — at the edge the
 *   thumb reaches;
 * - `panel`: on the payment's own page;
 * - `fill`: in the review queue, each button taking half its column.
 */
export async function ReviewActions({
	id,
	name,
	layout,
}: {
	id: string
	/** What the payment is called, so each button in a column is named for its own row. */
	name: string
	layout: "row" | "panel" | "fill"
}) {
	const t = await getTranslations("payments")
	const common = await getTranslations("common")
	const row = layout === "row"
	const fill = layout === "fill"

	const confirm = (
		<Action
			key="confirm"
			action={confirmPaidAction}
			id={id}
			label={row ? t("confirmShort") : t("review.confirm")}
			accessibleLabel={common("named", {
				label: row ? t("confirmShort") : t("review.confirm"),
				name,
			})}
			variant="honey"
			row={row}
			fill={fill}
		/>
	)
	const dismiss = (
		<Action
			key="dismiss"
			action={dismissReviewAction}
			id={id}
			label={row ? t("dismissShort") : t("review.dismiss")}
			accessibleLabel={common("named", {
				label: row ? t("dismissShort") : t("review.dismiss"),
				name,
			})}
			variant="outline"
			row={row}
			fill={fill}
		/>
	)

	return (
		<div
			className={
				row
					? "relative z-10 flex justify-end gap-2 px-4 pb-3"
					: "flex gap-2"
			}
		>
			{row ? [dismiss, confirm] : [confirm, dismiss]}
		</div>
	)
}

function Action({
	action,
	id,
	label,
	accessibleLabel,
	variant,
	row,
	fill,
}: {
	action: RowAction
	id: string
	label: string
	accessibleLabel: string
	variant: "honey" | "outline"
	row: boolean
	fill: boolean
}) {
	return (
		<ActionForm
			action={action}
			className={fill ? "flex-1" : undefined}
		>
			<input type="hidden" name="id" value={id} />
			<SubmitButton
				variant={variant}
				aria-label={accessibleLabel}
				size={row ? "xs" : "sm"}
				className={fill ? "w-full" : undefined}
			>
				{label}
			</SubmitButton>
		</ActionForm>
	)
}
