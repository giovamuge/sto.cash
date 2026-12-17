import Link from "next/link"
import { getTranslations } from "next-intl/server"

import {
	deleteAccountAction,
	signOutAction,
	signOutEverywhereAction,
} from "@/app/(app)/actions"
import { revokeApiKeyAction } from "@/app/(app)/settings/actions"
import { ApiKeyForm } from "@/app/(app)/settings/api-key-form"
import { PayoutPreview } from "@/app/(app)/settings/payout-preview"
import { PlanGroup } from "@/app/(app)/settings/plan-group"
import {
	PROFILE_FORM,
	ProfileSave,
} from "@/app/(app)/settings/profile-form"
import { ActionForm } from "@/components/action-form"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { CopyText } from "@/components/copy-text"
import { DateTime } from "@/components/date-time"
import { LanguageSwitcher } from "@/components/language-switcher"
import { SubmitButton } from "@/components/submit-button"
import { StatusLabel } from "@/components/ui/badge"
import {
	FormGroup,
	FormNote,
	FormRow,
	dangerActionClasses,
	rowInputClasses,
	textActionClasses,
} from "@/components/ui/form-rows"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { me } from "@/lib/api/auth"
import { listApiKeys } from "@/lib/api/api-keys"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getProfile } from "@/lib/api/profile"
import { publicUrl } from "@/lib/public-url"

export default async function SettingsPage() {
	const t = await getTranslations("settings")
	const common = await getTranslations("common")

	const [user, keys, payoutAccounts, profile, mailboxes] =
		await Promise.all([
			me(),
			listApiKeys(),
			listPayoutAccounts(),
			getProfile(),
			// Not having the address is no reason to lose the page.
			listConnectedMailboxes().catch(() => []),
		])

	const link = profile
		? publicUrl(`/${profile.slug}`).replace(/^https?:\/\//, "")
		: null
	const forwarding =
		mailboxes.find((mailbox) => mailbox.ingestAddress)
			?.ingestAddress ?? null
	const activeKeys = keys.filter((key) => !key.revokedAt)

	return (
		<>
			<PageHeader eyebrow={t("eyebrow")} title={t("title")} />

			<PageBody width="narrow">
				<Section className="px-5 pb-4.5">
					<FormGroup first title={t("profile")}>
						<FormRow
							label={t("displayName")}
							htmlFor="displayName"
						>
							<input
								id="displayName"
								name="displayName"
								form={PROFILE_FORM}
								defaultValue={user.displayName ?? ""}
								autoComplete="name"
								className={rowInputClasses}
							/>
						</FormRow>

						<FormRow label={t("email")}>
							<span className="min-w-0 flex-1 basis-52 break-all px-2.5 font-semibold">
								{user.email}
							</span>
							<StatusLabel
								tone={
									user.emailVerified
										? "paid"
										: "pending"
								}
							>
								{user.emailVerified
									? t("emailVerified")
									: t("emailNotVerified")}
							</StatusLabel>
						</FormRow>

						<FormRow
							label={t("personalLink")}
							className="py-2.5"
						>
							{link ? (
								<>
									<span className="min-w-0 flex-1 basis-40 break-all font-mono text-meta font-bold">
										{link}
									</span>
									<CopyText
										value={publicUrl(
											`/${profile?.slug}`,
										)}
										label={common("copy")}
										copiedLabel={common("copied")}
										accessibleLabel={common(
											"copyNamed",
											{
												name: t(
													"personalLink",
												),
											},
										)}
									/>
								</>
							) : (
								<span className="min-w-0 flex-1 basis-40 text-meta text-ink-600">
									{t("noLink")}
								</span>
							)}
							<Link
								href="/link"
								className={textActionClasses}
							>
								{t("manage")}
								<span className="sr-only">
									{" "}
									{t("personalLink")}
								</span>
							</Link>
						</FormRow>

						{forwarding ? (
							<FormRow
								label={t("forwardingAddress")}
								className="py-2.5"
							>
								<span className="min-w-0 flex-1 basis-40 break-all font-mono text-meta font-bold">
									{forwarding}
								</span>
								<Link
									href="/inbox"
									className={textActionClasses}
								>
									{t("manage")}
									<span className="sr-only">
										{" "}
										{t("forwardingAddress")}
									</span>
								</Link>
								<CopyText
									value={forwarding}
									label={common("copy")}
									copiedLabel={common("copied")}
									accessibleLabel={common(
										"copyNamed",
										{
											name: t(
												"forwardingAddress",
											),
										},
									)}
								/>
							</FormRow>
						) : null}

						<FormRow label={common("language")}>
							<LanguageSwitcher />
						</FormRow>
					</FormGroup>

					<FormGroup title={t("webhook.title")}>
						<FormRow
							label={t("webhook.endpoint")}
							htmlFor="defaultCallbackUrl"
						>
							<input
								id="defaultCallbackUrl"
								name="defaultCallbackUrl"
								form={PROFILE_FORM}
								type="url"
								defaultValue={
									user.defaultCallbackUrl ?? ""
								}
								placeholder={t(
									"callbackPlaceholder",
									{
										token: "{token}",
									},
								)}
								autoComplete="off"
								spellCheck={false}
								aria-describedby="callback-hint"
								className={`${rowInputClasses} font-mono text-meta sm:text-meta`}
							/>
						</FormRow>
						<FormNote className="py-2">
							<span id="callback-hint">
								{t("callbackUrlHint")}{" "}
								{t("callbackPlaceholders")}{" "}
								<code className="font-mono">
									{
										"{event} {token} {amount} {status}"
									}
								</code>
							</span>
						</FormNote>
						<ProfileSave />
					</FormGroup>

					<PlanGroup />

					<PayoutPreview accounts={payoutAccounts} />

					<FormGroup title={t("apiKeys.title")}>
						<FormNote>{t("apiKeys.hint")}</FormNote>
						{activeKeys.length === 0 ? (
							<FormNote>{t("apiKeys.empty")}</FormNote>
						) : null}
						{keys.map((key) => (
							<div
								key={key.id}
								className="flex flex-wrap items-center gap-x-3.5 gap-y-1 border-t-1.5 border-paper-300 py-2.5"
							>
								<span className="min-w-0 flex-1 basis-44 break-all font-mono text-meta font-bold">
									{key.name}{" "}
									<span className="font-medium text-ink-600">
										{key.keyPreview}…
									</span>
									{key.test ? (
										<span className="ml-1.5 rounded-tile bg-paper-200 px-1.5 py-0.5 font-sans text-xs">
											{t("apiKeys.testBadge")}
										</span>
									) : null}
								</span>
								<span className="text-xs text-ink-600">
									{t("apiKeys.created")}{" "}
									<DateTime
										value={key.createdAt}
										style="medium"
									/>{" "}
									· {t("apiKeys.lastUsed")}{" "}
									{key.lastUsedAt ? (
										<DateTime
											value={key.lastUsedAt}
											style="medium"
										/>
									) : (
										t("apiKeys.never")
									)}
								</span>
								{key.revokedAt ? (
									<StatusLabel tone="closed">
										{t("apiKeys.revoked")}
									</StatusLabel>
								) : (
									<ActionForm
										action={revokeApiKeyAction}
									>
										<input
											type="hidden"
											name="id"
											value={key.id}
										/>
										<SubmitButton
											variant="ghost"
											size="xs"
											aria-label={common(
												"named",
												{
													label: t(
														"apiKeys.revoke",
													),
													name: key.name,
												},
											)}
											className="h-auto px-0 text-ember no-underline hover:text-ember-600"
										>
											{t("apiKeys.revoke")}
										</SubmitButton>
									</ActionForm>
								)}
							</div>
						))}
						<ApiKeyForm />
					</FormGroup>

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
