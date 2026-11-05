import { getTranslations } from "next-intl/server"

import {
	EmptyState,
	SectionNote,
	SectionRow,
} from "@/components/ui/section-parts"
import { DateTime } from "@/components/date-time"
import { SubmitButton } from "@/components/submit-button"
import {
	deleteAccountAction,
	signOutAction,
	signOutEverywhereAction,
} from "@/app/(app)/actions"
import { ActionForm } from "@/components/action-form"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { LanguageSwitcher } from "@/components/language-switcher"
import { revokeApiKeyAction } from "@/app/(app)/settings/actions"
import { ApiKeyForm } from "@/app/(app)/settings/api-key-form"
import { PayoutPreview } from "@/app/(app)/settings/payout-preview"
import { ProfileForm } from "@/app/(app)/settings/profile-form"
import { PollStatus } from "@/components/poll-status"
import { Badge } from "@/components/ui/badge"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listApiKeys } from "@/lib/api/api-keys"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { me } from "@/lib/api/auth"

export default async function SettingsPage() {
	const t = await getTranslations("settings")
	const common = await getTranslations("common")

	const [user, keys, payoutAccounts] = await Promise.all([
		me(),
		listApiKeys(),
		listPayoutAccounts(),
	])

	return (
		<>
			<PageHeader
				title={t("title")}
				subtitle={t("subtitle")}
				aside={<PollStatus />}
			/>

			<PageBody>
				<Section
					title={t("profile").toUpperCase()}
					tone="action"
					aside={
						<Badge
							className={
								user.emailVerified
									? "bg-moss text-paper-50"
									: "bg-paper-50 text-ink"
							}
						>
							{user.emailVerified
								? t("emailVerified").toUpperCase()
								: t("emailNotVerified").toUpperCase()}
						</Badge>
					}
				>
					<ProfileForm user={user} />

					<SectionNote
						as="div"
						inset
						className="flex flex-wrap items-center gap-3"
					>
						<LanguageSwitcher />
						<span className="flex-1" />
						<form action={signOutAction}>
							<SubmitButton variant="outline" size="sm">
								{t("signOut")}
							</SubmitButton>
						</form>
						<form action={signOutEverywhereAction}>
							<SubmitButton variant="danger" size="sm">
								{t("signOutEverywhere")}
							</SubmitButton>
						</form>
					</SectionNote>
				</Section>

				<PayoutPreview accounts={payoutAccounts} />

				<Section
					title={t("apiKeys.title").toUpperCase()}
					aside={
						<span className="font-medium text-ink-600">
							{keys.length}
						</span>
					}
				>
					<SectionRow
						as="p"
						className="text-xs text-ink-700"
					>
						{t("apiKeys.hint")}
					</SectionRow>

					{keys.length === 0 ? (
						<EmptyState
							compact
							className="border-b border-paper-300"
						>
							{t("apiKeys.empty")}
						</EmptyState>
					) : (
						<ul>
							{keys.map((key) => (
								<SectionRow
									as="li"
									key={key.id}
									className="grid items-center gap-4 text-xs sm:grid-cols-[1fr_130px_130px_100px]"
								>
									<span>
										<span className="font-bold">
											{key.name}
										</span>
										<code className="ml-2 font-mono text-xs text-ink-600">
											{key.keyPreview}…
										</code>
									</span>
									<span className="text-xs text-ink-600">
										{t("apiKeys.created")}{" "}
										<DateTime
											value={key.createdAt}
											style="medium"
										/>
									</span>
									<span className="text-xs text-ink-600">
										{t("apiKeys.lastUsed")}{" "}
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
										<Badge className="bg-ink text-paper-100">
											{t(
												"apiKeys.revoked",
											).toUpperCase()}
										</Badge>
									) : (
										<ActionForm
											action={
												revokeApiKeyAction
											}
										>
											<input
												type="hidden"
												name="id"
												value={key.id}
											/>
											<SubmitButton
												variant="outline"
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
												className="hover:border-ember-600 hover:bg-ember-600 hover:text-paper-50"
											>
												{t("apiKeys.revoke")}
											</SubmitButton>
										</ActionForm>
									)}
								</SectionRow>
							))}
						</ul>
					)}

					<ApiKeyForm />
				</Section>

				<Section
					title={t("deleteAccount.title").toUpperCase()}
				>
					<div className="flex flex-col gap-3 p-4">
						<p className="text-body text-ink-700">
							{t("deleteAccount.hint")}
						</p>
						<ConfirmSubmit
							action={deleteAccountAction}
							fields={{}}
							label={t("deleteAccount.submit")}
							confirm={t("deleteAccount.confirm")}
							keep={t("deleteAccount.keep")}
						/>
					</div>
				</Section>
			</PageBody>
		</>
	)
}
