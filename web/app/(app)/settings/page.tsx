import { getTranslations } from "next-intl/server"

import {
	deleteAccountAction,
	signOutAction,
	signOutEverywhereAction,
} from "@/app/(app)/actions"
import { ApiKeysGroup } from "@/app/(app)/settings/api-keys-group"
import { PayoutPreview } from "@/app/(app)/settings/payout-preview"
import { PlanGroup } from "@/app/(app)/settings/plan-group"
import { ProfileGroup } from "@/app/(app)/settings/profile-group"
import { WebhookGroup } from "@/app/(app)/settings/webhook-group"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { SubmitButton } from "@/components/submit-button"
import {
	FormGroup,
	FormRow,
	dangerActionClasses,
} from "@/components/ui/form-rows"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { me } from "@/lib/api/auth"
import { listApiKeys } from "@/lib/api/api-keys"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getProfile } from "@/lib/api/profile"

export default async function SettingsPage() {
	const t = await getTranslations("settings")

	const [user, keys, payoutAccounts, profile, mailboxes] =
		await Promise.all([
			me(),
			listApiKeys(),
			listPayoutAccounts(),
			getProfile(),
			// Not having the address is no reason to lose the page.
			listConnectedMailboxes().catch(() => []),
		])

	const forwarding =
		mailboxes.find((mailbox) => mailbox.ingestAddress)
			?.ingestAddress ?? null

	return (
		<>
			<PageHeader eyebrow={t("eyebrow")} title={t("title")} />

			<PageBody width="narrow">
				<Section className="px-5 pb-4.5">
					<ProfileGroup
						user={user}
						slug={profile?.slug ?? null}
						forwarding={forwarding}
					/>
					<WebhookGroup
						callbackUrl={user.defaultCallbackUrl}
					/>
					<PlanGroup />

					<PayoutPreview accounts={payoutAccounts} />

					<ApiKeysGroup keys={keys} />
					<FormGroup title={t("devices.title")}>
						<form action={signOutEverywhereAction}>
							<FormRow wide label={t("devices.hint")}>
								<SubmitButton
									variant="ghost"
									size="xs"
									className="h-auto px-0 text-ember no-underline hover:text-ember-600"
								>
									{t("signOutEverywhere")}
								</SubmitButton>
							</FormRow>
						</form>
					</FormGroup>

					<FormGroup title={t("deleteAccount.title")}>
						<FormRow wide label={t("deleteAccount.hint")}>
							<ConfirmSubmit
								action={deleteAccountAction}
								fields={{}}
								label={t("deleteAccount.submit")}
								confirm={t("deleteAccount.confirm")}
								keep={t("deleteAccount.keep")}
								triggerClassName="h-auto px-0 text-meta text-ember no-underline hover:text-ember-600"
							/>
						</FormRow>
					</FormGroup>

					<form
						action={signOutAction}
						className="mt-2 border-t-2 border-ink pt-4"
					>
						<SubmitButton
							variant="ghost"
							size="xs"
							className={`${dangerActionClasses} h-auto px-0 text-body`}
						>
							{t("signOut")}
						</SubmitButton>
					</form>
				</Section>
			</PageBody>
		</>
	)
}
