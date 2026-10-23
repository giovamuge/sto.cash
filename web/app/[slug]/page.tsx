import type { Metadata } from "next"
import { cookies } from "next/headers"
import { notFound, redirect } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { PasscodeGate } from "@/app/[slug]/passcode-gate"
import { ProfileMethods } from "@/app/[slug]/profile-methods"
import { PayerServiceUnavailable } from "@/app/pay/[token]/service-unavailable"
import { Messages } from "@/components/messages"
import {
	getPublicAvatar,
	getPublicProfile,
	profileCookieName,
} from "@/lib/api/public-profile"
import { PublicCard } from "@/components/public-card"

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

	const avatar =
		result.kind === "found" && result.profile.hasAvatar
			? await getPublicAvatar(slug, token)
			: null

	return (
		<PublicCard
			aside={
				<span className="font-mono text-xs text-ink-600">
					/{slug}
				</span>
			}
			footer={t("footer")}
		>
			{result.kind === "locked" ? (
				<div className="flex flex-col items-center gap-2 px-5 py-10">
					<span aria-hidden="true" className="text-3xl">
						🔒
					</span>
					<p className="max-w-[36ch] pb-2 text-center text-sm text-ink-700">
						{t("lockedHint")}
					</p>
					<Messages namespaces={["profilePage"]}>
						<PasscodeGate slug={slug} />
					</Messages>
				</div>
			) : (
				<>
					<div className="flex flex-col items-center gap-2 px-5 pb-1 pt-7 text-center">
						{avatar ? (
							// eslint-disable-next-line @next/next/no-img-element -- a data URL, nothing to optimise
							<img
								src={avatar}
								alt=""
								className="h-20 w-20 rounded-full border-3 border-ink object-cover"
							/>
						) : (
							<span className="flex h-20 w-20 items-center justify-center rounded-full border-3 border-ink bg-ember text-3xl font-bold text-white">
								{result.profile.displayName
									.trim()
									.charAt(0)
									.toUpperCase()}
							</span>
						)}
						<h1 className="text-2xl font-bold">
							{result.profile.displayName}
						</h1>
						{result.profile.message ? (
							<p className="max-w-[40ch] text-[15px] text-ink-700">
								{result.profile.message}
							</p>
						) : null}
					</div>

					<ProfileMethods
						methods={result.profile.methods}
					/>
				</>
			)}
		</PublicCard>
	)
}
