import { getTranslations } from "next-intl/server"

import { DateTime } from "@/components/date-time"
import { StatusLabel } from "@/components/ui/badge"
import {
	FormGroup,
	FormNote,
	FormRow,
	textActionClasses,
} from "@/components/ui/form-rows"
import { getPlan } from "@/lib/api/plan"

/**
 * The account's Cloud plan and how much of it is used. Nothing on a
 * self-hosted deployment, where nothing is counted, and nothing when the API
 * cannot say: a missing plan is no reason to lose the settings page.
 */
export async function PlanGroup() {
	const t = await getTranslations("settings.plan")
	const plan = await getPlan().catch(() => null)

	if (!plan?.plan) {
		return null
	}

	const pro = plan.plan === "pro"

	return (
		<FormGroup title={t("title")}>
			<FormRow label={t("current")}>
				<span className="min-w-0 flex-1 basis-40 px-2.5 font-semibold">
					{pro ? t("pro") : t("free")}
				</span>
				{pro && plan.proUntil ? (
					<StatusLabel tone="paid">
						<span>
							{t("until")}{" "}
							<DateTime
								value={plan.proUntil}
								style="medium"
							/>
						</span>
					</StatusLabel>
				) : null}
			</FormRow>
			<FormRow label={t("payments")}>
				<span className="min-w-0 flex-1 px-2.5 tabular-nums">
					{plan.limits.paymentsPerMonth === null
						? t("usedUnlimited", {
								used: plan.usage.paymentsThisMonth,
							})
						: t("used", {
								used: plan.usage.paymentsThisMonth,
								limit: plan.limits.paymentsPerMonth,
							})}
				</span>
			</FormRow>
			<FormRow label={t("mailboxes")}>
				<span className="min-w-0 flex-1 px-2.5 tabular-nums">
					{plan.limits.mailboxes === null
						? t("usedUnlimited", {
								used: plan.usage.mailboxes,
							})
						: t("used", {
								used: plan.usage.mailboxes,
								limit: plan.limits.mailboxes,
							})}
				</span>
			</FormRow>
			<FormRow label={t("bankFeed")}>
				<span className="min-w-0 flex-1 px-2.5">
					{plan.limits.bankFeed
						? t("included")
						: t("proOnly")}
				</span>
			</FormRow>
			{plan.upgradeUrl ? (
				<FormRow
					wide
					label={pro ? t("renewHint") : t("upgradeHint")}
				>
					<a
						href={plan.upgradeUrl}
						target="_blank"
						rel="noopener noreferrer"
						className={textActionClasses}
					>
						{pro ? t("renew") : t("upgrade")} ↗
					</a>
				</FormRow>
			) : (
				<FormNote>{t("manual")}</FormNote>
			)}
		</FormGroup>
	)
}
