import { Suspense } from "react"
import { getTranslations } from "next-intl/server"

import { AvatarField } from "@/app/(app)/link/avatar-field"
import { ProfileForm } from "@/app/(app)/link/profile-form"
import { QuickAdd } from "@/app/(app)/payout-methods/quick-add"
import { SharePanel } from "@/components/share/share-panel"
import { StatusLabel } from "@/components/ui/badge"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { FormGroup, FormRow } from "@/components/ui/form-rows"
import { Section } from "@/components/ui/section"
import { SectionSkeleton } from "@/components/ui/skeleton"
import { me } from "@/lib/api/auth"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getProfile } from "@/lib/api/profile"
import { bankFromIban } from "@/lib/banks/from-iban"
import { formatIban } from "@/lib/banks/iban"
import { displayKindOf, handleOf } from "@/lib/payouts/method"
import { publicUrl } from "@/lib/public-url"

/**
 * The owner's permanent link. First visit: set it up. Every visit after: the
 * link ready to send, and its settings underneath.
 */
export default async function LinkPage() {
	const t = await getTranslations("link")
	const share = await getTranslations("share")
	const nav = await getTranslations("nav")
	const [profile, accounts, user] = await Promise.all([
		getProfile(),
		listPayoutAccounts(),
		me(),
	])
	const url = profile ? publicUrl(`/${profile.slug}`) : null

	return (
		<>
			<PageHeader
				title={t("title")}
				back={{
					href: "/settings",
					label: nav("settings"),
				}}
			/>
			<PageBody width="narrow">
				{profile && url ? (
					profile.isPublished ? (
						<Suspense fallback={<SectionSkeleton />}>
							<SharePanel
								title={share("profileTitle")}
								url={url}
								subject={share("profileSubject", {
									name: profile.displayName,
								})}
								message={share("profileMessage")}
								hint={
									profile.requiresPasscode
										? share(
												"profileHintProtected",
											)
										: share("profileHint")
								}
							/>
						</Suspense>
					) : (
						<p className="rounded-tile border-2 border-dashed border-paper-400 bg-paper-150 px-3 py-2 text-meta font-bold">
							{t("hiddenNotice")}
						</p>
					)
				) : null}

				{profile ? (
					<Section
						title={t("codesTitle")}
						bodyClassName="px-4 py-3.5"
						aside={
							<ButtonLink
								href="/link/codes"
								variant="outline"
								size="sm"
							>
								{t("codesOpen")}
							</ButtonLink>
						}
					>
						<p className="text-meta text-ink-700">
							{t("codesHint")}
						</p>
					</Section>
				) : null}

				{accounts.length === 0 ? (
					<Section title={t("firstAccount")} tone="action">
						<QuickAdd
							defaultHolder={
								user.displayName ?? undefined
							}
						/>
					</Section>
				) : (
					<Section className="px-5 pb-4.5">
						{profile ? (
							<FormGroup
								first
								title={t("profileTitle")}
							>
								<AvatarField
									hasAvatar={Boolean(
										profile.hasAvatar,
									)}
									name={profile.displayName}
								/>
								<FormRow label={t("state")}>
									<StatusLabel
										tone={
											profile.isPublished
												? "paid"
												: "closed"
										}
									>
										{profile.isPublished
											? t("status.published")
											: t("status.hidden")}
									</StatusLabel>
									<StatusLabel
										tone={
											profile.requiresPasscode
												? "pending"
												: "closed"
										}
									>
										{profile.requiresPasscode
											? t("status.protected")
											: t("status.open")}
									</StatusLabel>
								</FormRow>
							</FormGroup>
						) : null}
						<ProfileForm
							profile={profile}
							accounts={accounts.map((account) => ({
								id: account.id,
								displayName: account.displayName,
								kind: displayKindOf(account),
								// Named here, on the server: the bank register
								// stays out of the browser.
								detail: account.iban
									? (bankFromIban(account.iban)
											?.name ??
										formatIban(account.iban))
									: (handleOf(account) ?? null),
							}))}
							defaultName={
								user.displayName ??
								user.email.split("@")[0] ??
								""
							}
							host={publicUrl("/")
								.replace(/^https?:\/\//, "")
								.slice(0, -1)}
						/>
					</Section>
				)}
			</PageBody>
		</>
	)
}
