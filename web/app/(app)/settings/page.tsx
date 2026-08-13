import { getFormatter, getTranslations } from "next-intl/server"

import { signOutEverywhereAction } from "@/app/(app)/actions"
import { revokeApiKeyAction } from "@/app/(app)/settings/actions"
import { ApiKeyForm } from "@/app/(app)/settings/api-key-form"
import { PayoutPreview } from "@/app/(app)/settings/payout-preview"
import { ProfileForm } from "@/app/(app)/settings/profile-form"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Card, CardTitle } from "@/components/ui/card"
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
		<div className="stagger-nbrtlsm mx-auto max-w-2xl space-y-6">
			<h1 className="text-2xl font-extrabold">{t("title")}</h1>

			<Card className="space-y-4">
				<CardTitle>{t("profile")}</CardTitle>
				<Badge
					className={
						user.emailVerified
							? "bg-green-300"
							: "bg-orange-300"
					}
				>
					{user.emailVerified
						? t("emailVerified")
						: t("emailNotVerified")}
				</Badge>

				<ProfileForm user={user} />

				<form
					action={signOutEverywhereAction}
					className="border-t-2 border-black pt-4"
				>
					<Button type="submit" variant="danger" size="sm">
						{t("signOutEverywhere")}
					</Button>
				</form>
			</Card>

			<PayoutPreview accounts={payoutAccounts} />

			<Card className="space-y-4">
				<CardTitle>{t("apiKeys.title")}</CardTitle>
				<p className="text-sm text-neutral-700">
					{t("apiKeys.hint")}
				</p>

				{keys.length === 0 ? (
					<p className="text-sm text-neutral-600">
						{t("apiKeys.empty")}
					</p>
				) : (
					<ul className="space-y-2">
						{keys.map((key) => (
							<li
								key={key.id}
								className="flex flex-wrap items-center gap-x-4 gap-y-1 border-2 border-black bg-golden-bell-50 px-3 py-2"
							>
								<span className="text-sm font-semibold">
									{key.name}
								</span>
								<code className="font-token text-xs">
									{key.keyPreview}…
								</code>
								<span className="text-xs text-neutral-600">
									{t("apiKeys.lastUsed")}:{" "}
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
								<span className="ml-auto">
									{key.revokedAt ? (
										<Badge className="bg-neutral-200">
											{t("apiKeys.revoked")}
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
												variant="ghost"
												size="sm"
											>
												{t("apiKeys.revoke")}
											</Button>
										</form>
									)}
								</span>
							</li>
						))}
					</ul>
				)}

				<ApiKeyForm />
			</Card>
		</div>
	)
}
