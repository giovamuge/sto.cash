import { getTranslations } from "next-intl/server"

import { AvatarField } from "@/app/(app)/link/avatar-field"
import { ProfileForm } from "@/app/(app)/link/profile-form"
import { QuickAdd } from "@/app/(app)/payout-methods/quick-add"
import { SharePanel } from "@/components/share/share-panel"
import { Badge } from "@/components/ui/badge"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { Section } from "@/components/ui/section"
import { me } from "@/lib/api/auth"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getOwnAvatar, getProfile } from "@/lib/api/profile"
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
	const avatar = profile?.hasAvatar ? await getOwnAvatar() : null

	return (
		<>
			<PageHeader title={t("title")} subtitle={t("subtitle")} />
			<PageBody>
				{saved ? (
					<p
						role="status"
						className="anim-pop rounded-xl border-2 border-moss bg-moss/15 px-3 py-2 text-xs font-bold text-moss"
					>
						✓ {t("saved")}
					</p>
				) : null}

				{profile && url ? (
					profile.isPublished ? (
						<SharePanel
							title={share("profileTitle")}
							url={url}
							subject={share("profileSubject", {
								name: profile.displayName,
							})}
							message={share("profileMessage")}
							hint={
								profile.requiresPasscode
									? share("profileHintProtected")
									: share("profileHint")
							}
						/>
					) : (
						<p className="rounded-xl border-2 border-ink bg-paper-200 px-3 py-2 text-xs font-bold">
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
								avatar={avatar}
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
							accounts={accounts}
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
