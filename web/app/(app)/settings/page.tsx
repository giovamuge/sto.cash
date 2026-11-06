import Link from "next/link"
import { getTranslations } from "next-intl/server"

import {
	EmptyState,
	SectionNote,
	RowIcon,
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
import { Avatar } from "@/components/ui/avatar"
import { StatusLabel } from "@/components/ui/badge"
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
			/>

			<PageBody>
				<Section
					title={t("profile")}
					tone="action"
					aside={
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
					}
				>
					<div className="flex items-center gap-3 border-b-1.5 border-paper-300 px-4 py-3.5">
							<Avatar name={user.displayName} size="lg" />
							<div className="min-w-0">
								<p className="truncate text-title font-bold">
									{user.displayName ?? user.email}
								</p>
								<p className="truncate text-meta text-ink-600">
									{user.email}
								</p>
							</div>
						</div>
						<ProfileForm user={user} />

					<SectionRow className="flex items-center justify-between gap-3">
						<div className="min-w-0">
							<p className="text-meta font-bold">
								{t("link.title")}
							</p>
							<p className="text-meta text-ink-600">
								{t("link.hint")}
							</p>
						</div>
						<Link href="/link" className="font-bold">
							{t("link.open")} ›
						</Link>
					</SectionRow>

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
					title={t("apiKeys.title")}
					aside={
						<span className="font-medium text-ink-600">
							{keys.length}
						</span>
					}
				>
					<SectionRow
						as="p"
						className="text-meta text-ink-700"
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
									className="grid items-center gap-4 text-meta sm:grid-cols-[1fr_130px_130px_100px]"
								>
									<span className="flex items-center gap-3">
										<RowIcon tone="violet">
											{key.name
												.slice(0, 1)
												.toUpperCase()}
										</RowIcon>
										<span className="font-bold">
											{key.name}
										</span>
										<code className="ml-2 font-mono text-meta text-ink-600">
											{key.keyPreview}…
										</code>
									</span>
									<span className="text-meta text-ink-600">
										{t("apiKeys.created")}{" "}
										<DateTime
											value={key.createdAt}
											style="medium"
										/>
									</span>
									<span className="text-meta text-ink-600">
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
										<StatusLabel tone="closed">
											{t("apiKeys.revoked")}
										</StatusLabel>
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

				<Section title={t("deleteAccount.title")} tone="alert">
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
