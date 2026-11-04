import { Suspense } from "react"
import { getTranslations } from "next-intl/server"

import { AvatarField } from "@/app/(app)/link/avatar-field"
import { ProfileForm } from "@/app/(app)/link/profile-form"
import { QuickAdd } from "@/app/(app)/payout-methods/quick-add"
import { SharePanel } from "@/components/share/share-panel"
import { Badge } from "@/components/ui/badge"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { SectionSkeleton } from "@/components/ui/skeleton"
import { FormSuccess } from "@/components/ui/field"
import { me } from "@/lib/api/auth"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getProfile } from "@/lib/api/profile"
import { bankFromIban } from "@/lib/banks/from-iban"
import { formatIban } from "@/lib/banks/iban"
import { handleOf, primaryMethodOf } from "@/lib/payouts/method"
import { publicUrl } from "@/lib/public-url"

/**
 * The owner's permanent link. First visit: set it up. Every visit after: the
 * link ready to send, and its settings underneath.
 */
export default async function LinkPage({
	searchParams,
}: {
	searchParams: Promise<{ saved?: string }>
}) {
	const t = await getTranslations("link")
	const share = await getTranslations("share")
	const [profile, accounts, user, { saved }] = await Promise.all([
		getProfile(),
		listPayoutAccounts(),
		me(),
		searchParams,
	])
	const url = profile ? publicUrl(`/${profile.slug}`) : null

	return (
		<>
			<PageHeader title={t("title")} subtitle={t("subtitle")} />
			<PageBody>
				{saved ? (
					<FormSuccess>✓ {t("saved")}</FormSuccess>
				) : null}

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
						<p className="rounded-tile border-2 border-ink bg-paper-200 px-3 py-2 text-xs font-bold">
							{t("hiddenNotice")}
						</p>
					)
				) : null}

				{accounts.length === 0 ? (
					<Section
						title={t("firstAccount").toUpperCase()}
						tone="action"
					>
						<QuickAdd
							defaultHolder={
								user.displayName ?? undefined
							}
						/>
					</Section>
				) : (
					<>
						{profile ? (
							<AvatarField
								hasAvatar={Boolean(profile.hasAvatar)}
								name={profile.displayName}
							/>
						) : null}
						{profile ? (
							<div className="flex flex-wrap gap-2">
								<Badge
									className={
										profile.isPublished
											? "bg-moss text-paper-50"
											: "bg-ink text-paper-100"
									}
								>
									{(profile.isPublished
										? t("status.published")
										: t("status.hidden")
									).toUpperCase()}
								</Badge>
								<Badge className="bg-paper-50 text-ink">
									{(profile.requiresPasscode
										? t("status.protected")
										: t("status.open")
									).toUpperCase()}
								</Badge>
							</div>
						) : null}
						<ProfileForm
							profile={profile}
							accounts={accounts.map((account) => ({
								id: account.id,
								displayName: account.displayName,
								kind:
									primaryMethodOf(account) ??
									"iban",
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
							origin={publicUrl("/").slice(0, -1)}
						/>
					</>
				)}
			</PageBody>
		</>
	)
}
