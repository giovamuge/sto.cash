import { getTranslations } from "next-intl/server"
import { SubmitButton } from "@/components/submit-button"

import { AuthTitle } from "@/app/(auth)/auth-title"
import { ButtonLink } from "@/components/ui/button"
import { Card } from "@/components/ui/card"
import { verifyEmail } from "@/lib/api/auth"
import { resendVerificationAction } from "@/app/(auth)/actions"

/**
 * Serves both halves of the flow: the "check your inbox" screen after signing
 * up, and the landing page for the emailed link. Which one is decided by
 * whether a token is present, so a single URL covers the whole journey.
 */
export default async function VerifyEmailPage({
	searchParams,
}: {
	searchParams: Promise<{ token?: string; resent?: string }>
}) {
	const t = await getTranslations("auth.verifyEmail")
	const { token, resent } = await searchParams

	let outcome: "pending" | "verified" | "invalid" = "pending"

	if (token) {
		outcome = await verifyEmail(token).then(
			() => "verified" as const,
			// Unknown, already spent and expired are one case on purpose —
			// the API refuses to say which, and so does this page.
			() => "invalid" as const,
		)
	}

	return (
		<Card className="flex w-full max-w-[400px] flex-col gap-3.5 px-6 py-6.5">
			<AuthTitle title={t("title")} subtitle={t(outcome)} />
			{resent && outcome === "pending" ? (
				<p role="status" className="text-body font-bold">
					{t("resent")}
				</p>
			) : null}

			{outcome === "verified" ? (
				<ButtonLink href="/payments" size="lg" className="w-full">
					{t("continue")} →
				</ButtonLink>
			) : (
				<form action={resendVerificationAction}>
					<SubmitButton
						variant="outline"
						size="lg"
						className="w-full"
					>
						{t("resend")}
					</SubmitButton>
				</form>
			)}
		</Card>
	)
}
