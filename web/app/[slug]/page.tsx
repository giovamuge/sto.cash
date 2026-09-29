import type { Metadata } from "next"
import { cookies } from "next/headers"
import { notFound, redirect } from "next/navigation"
import { getTranslations } from "next-intl/server"

import { PasscodeGate } from "@/app/[slug]/passcode-gate"
import { ProfileMethods } from "@/app/[slug]/profile-methods"
import { PayerServiceUnavailable } from "@/app/pay/[token]/service-unavailable"
import { Messages } from "@/components/messages"
import { Button } from "@/components/ui/button"
import {
	getPublicProfile,
	profileCookieName,
} from "@/lib/api/public-profile"
import { parseAmount } from "@/lib/money"

/**
 * sto.cash/{slug}: how to pay someone, with no amount and no payment behind
 * it. Public by default; behind a six-digit code when the owner set one.
 *
 * Never indexed. A page listing someone's IBAN is meant for the people they
 * send it to, not for whoever searches their name.
 */
export const metadata: Metadata = {
	robots: { index: false, follow: false },
}

export default async function ProfilePage({
	params,
	searchParams,
}: {
	params: Promise<{ slug: string }>
	searchParams: Promise<{ importo?: string }>
}) {
	const [{ slug: raw }, { importo }] = await Promise.all([
		params,
		searchParams,
	])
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

	const parsed = importo ? parseAmount(importo) : null
	const amount = parsed !== null && parsed > 0 ? parsed : undefined

	return (
		<main className="flex min-h-dvh items-center justify-center px-4 py-8">
			<div className="anim-enter w-full max-w-[520px] overflow-hidden rounded-card border-3 border-ink bg-paper-50">
				<header className="flex items-center justify-between gap-3 border-b-3 border-ink bg-paper-200 px-6 py-5">
					<span className="text-lg font-bold">
						sto<span className="text-ember">.cash</span>
					</span>
					<span className="font-mono text-[11px] text-ink-600">
						/{slug}
					</span>
				</header>

				{result.kind === "locked" ? (
					<div className="flex flex-col items-center gap-2 px-6 py-8">
						<span aria-hidden="true" className="text-3xl">
							🔒
						</span>
						<p className="max-w-[36ch] pb-2 text-center text-xs text-ink-700">
							{t("lockedHint")}
						</p>
						<Messages namespaces={["profilePage"]}>
							<PasscodeGate slug={slug} />
						</Messages>
					</div>
				) : (
					<>
						<div className="flex flex-col items-center gap-2 px-6 pb-2 pt-6 text-center">
							<span className="flex h-[72px] w-[72px] items-center justify-center rounded-full border-3 border-ink bg-ember text-2xl font-bold text-white">
								{result.profile.displayName
									.trim()
									.charAt(0)
									.toUpperCase()}
							</span>
							<h1 className="text-xl font-bold">
								{result.profile.displayName}
							</h1>
							{result.profile.message ? (
								<p className="max-w-[40ch] text-sm text-ink-700">
									{result.profile.message}
								</p>
							) : null}
						</div>

						<form
							className="mx-6 mt-3 flex items-end gap-2"
							method="get"
						>
							<label className="flex flex-1 flex-col gap-1">
								<span className="micro-label">
									{t("amount")}
								</span>
								<input
									name="importo"
									defaultValue={
										amount
											?.toFixed(2)
											.replace(".", ",") ?? ""
									}
									inputMode="decimal"
									placeholder={t(
										"amountPlaceholder",
									)}
									className="h-11 rounded-xl border-2 border-ink bg-paper-100 px-3 font-mono text-lg font-bold outline-none focus:ring-2 focus:ring-ink"
								/>
							</label>
							<Button
								type="submit"
								variant="outline"
								className="h-11"
							>
								{t("apply")}
							</Button>
						</form>
						<ProfileMethods
							methods={result.profile.methods}
							amount={amount}
						/>
					</>
				)}

				<p className="border-t-2 border-dashed border-paper-400 px-6 py-3 text-center text-[10px] text-paper-600">
					{t("footer")}
				</p>
			</div>
		</main>
	)
}
