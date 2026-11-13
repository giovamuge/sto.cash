import type { Metadata } from "next"
import { cookies } from "next/headers"
import { notFound, redirect } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { PasscodeGate } from "@/app/[slug]/passcode-gate"
import { ProfileMethods } from "@/app/[slug]/profile-methods"
import { PayerServiceUnavailable } from "@/app/pay/[token]/service-unavailable"
import { Messages } from "@/components/messages"
import {
	getPublicProfile,
	profileCookieName,
} from "@/lib/api/public-profile"
import { PublicCard } from "@/components/public-card"
import { Avatar } from "@/components/ui/avatar"
import { publicUrl } from "@/lib/public-url"

/**
 * sto.cash/{slug}: how to pay someone — their coordinates and nothing else.
 * No amount, by design: an amount belongs to a request, and a request has its
 * own link (/pay/{token}) with the amount already in it. Public by default;
 * behind a six-digit code when the owner set one.
 *
 * Never indexed. A page listing someone's IBAN is meant for the people they
 * send it to, not for whoever searches their name.
 */
export const metadata: Metadata = {
	robots: { index: false, follow: false },
}

export default async function ProfilePage({
	params,
}: {
	params: Promise<{ slug: string }>
}) {
	const { slug: raw } = await params
	const slug = raw.toLowerCase()
	if (slug !== raw) {
		redirect(`/${slug}`)
	}

	const t = await getTranslations("profilePage")
	const token = (await cookies()).get(
		profileCookieName(slug),
	)?.value
	const result = await getPublicProfile(slug, token)

	if (result.kind === "unavailable") {
		return <PayerServiceUnavailable />
	}

	if (result.kind === "notFound") {
		notFound()
	}

	return (
		<PublicCard
			aside={
				<span className="font-mono text-meta font-semibold text-ink-600">
					{publicUrl(`/${slug}`).replace(
						/^https?:\/\//,
						"",
					)}
				</span>
			}
			footer={t("footer", {
				name:
					result.kind === "locked"
						? t("thePayee")
						: result.profile.displayName,
			})}
		>
			{result.kind === "locked" ? (
				<section className="section-shell flex flex-col items-center gap-3.5 p-5.5 text-center">
					<svg
						viewBox="0 0 48 48"
						width="44"
						height="44"
						aria-hidden="true"
					>
						<path
							d="M15 21 V15 A9 9 0 0 1 33 15 V21"
							fill="none"
							strokeWidth="3.5"
							strokeLinecap="round"
							className="stroke-ink"
						/>
						<rect
							x="9"
							y="20"
							width="30"
							height="23"
							rx="6"
							strokeWidth="3"
							className="fill-honey stroke-ink"
						/>
						<circle
							cx="24"
							cy="30"
							r="3"
							className="fill-ink"
						/>
						<path
							d="M24 32 V36"
							strokeWidth="3"
							strokeLinecap="round"
							className="stroke-ink"
						/>
					</svg>
					<p className="max-w-[36ch] text-lead font-semibold text-pretty">
						{t("lockedHint")}
					</p>
					<Messages namespaces={["profilePage"]}>
						<PasscodeGate slug={slug} />
					</Messages>
				</section>
			) : (
				<>
					<div className="flex items-center gap-3.5">
						<Avatar
							name={result.profile.displayName}
							size="lg"
							src={
								result.profile.hasAvatar
									? `/${slug}/avatar`
									: undefined
							}
						/>
						<div className="min-w-0">
							<p className="text-meta text-ink-600">
								{t("paying")}
							</p>
							<h1 className="text-display-xs font-bold leading-tight tracking-title">
								{result.profile.displayName}
							</h1>
						</div>
					</div>
					{result.profile.message ? (
						<p className="text-lead text-ink-700">
							{result.profile.message}
						</p>
					) : null}

					<ProfileMethods
						methods={result.profile.methods}
						name={result.profile.displayName}
					/>
				</>
			)}
		</PublicCard>
	)
}
