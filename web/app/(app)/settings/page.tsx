import { getFormatter, getTranslations } from "next-intl/server"

import {
	deleteAccountAction,
	signOutAction,
	signOutEverywhereAction,
} from "@/app/(app)/actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { LanguageSwitcher } from "@/components/language-switcher"
import { revokeApiKeyAction } from "@/app/(app)/settings/actions"
import { ApiKeyForm } from "@/app/(app)/settings/api-key-form"
import { PayoutPreview } from "@/app/(app)/settings/payout-preview"
import { ProfileForm } from "@/app/(app)/settings/profile-form"
import { PollStatus } from "@/components/poll-status"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { listApiKeys } from "@/lib/api/api-keys"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { me } from "@/lib/api/auth"

export default async function SettingsPage() {
	const t = await getTranslations("settings")
	const format = await getFormatter()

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

					<div className="flex flex-wrap items-center gap-3 border-t-2 border-dashed border-paper-400 bg-paper-200 p-4">
						<LanguageSwitcher />
						<span className="flex-1" />
						<form action={signOutAction}>
							<Button
								type="submit"
								variant="outline"
								size="sm"
							>
								{t("signOut")}
							</Button>
						</form>
						<form action={signOutEverywhereAction}>
							<Button
								type="submit"
								variant="danger"
								size="sm"
							>
								{t("signOutEverywhere")}
							</Button>
						</form>
					</div>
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
					<p className="border-b border-paper-300 px-4 py-3 text-[11px] text-ink-700">
						{t("apiKeys.hint")}
					</p>

					{keys.length === 0 ? (
						<p className="border-b border-paper-300 px-4 py-6 text-center text-[11px] text-ink-600">
							{t("apiKeys.empty")}
						</p>
					) : (
						<ul>
							{keys.map((key) => (
								<li
									key={key.id}
									className="grid items-center gap-4 border-b border-paper-300 px-4 py-3 text-xs sm:grid-cols-[1fr_130px_130px_100px]"
								>
									<span>
										<span className="font-bold">
											{key.name}
										</span>
										<code className="ml-2 font-mono text-[11px] text-ink-600">
											{key.keyPreview}…
										</code>
									</span>
									<span className="text-[11px] text-ink-600">
										{t("apiKeys.created")}{" "}
										{format.dateTime(
											new Date(key.createdAt),
											{ dateStyle: "medium" },
										)}
									</span>
									<span className="text-[11px] text-ink-600">
										{t("apiKeys.lastUsed")}{" "}
										{key.lastUsedAt
											? format.dateTime(
													new Date(
														key.lastUsedAt,
													),
													{
														dateStyle:
															"medium",
													},
												)
											: t("apiKeys.never")}
									</span>
									{key.revokedAt ? (
										<Badge className="bg-ink text-paper-100">
											{t(
												"apiKeys.revoked",
											).toUpperCase()}
										</Badge>
									) : (
										<form
											action={
												revokeApiKeyAction
											}
										>
											<input
												type="hidden"
												name="id"
												value={key.id}
											/>
											<Button
												type="submit"
												variant="outline"
												size="xs"
												className="hover:border-ember-600 hover:bg-ember-600 hover:text-paper-50"
											>
												{t("apiKeys.revoke")}
											</Button>
										</form>
									)}
								</li>
							))}
						</ul>
					)}

					<ApiKeyForm />
				</Section>

				<Section
					title={t("deleteAccount.title").toUpperCase()}
				>
					<div className="flex flex-col gap-3 p-4">
						<p className="text-[13px] text-ink-700">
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
