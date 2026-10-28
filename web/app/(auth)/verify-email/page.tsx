import Link from "next/link"
import { getTranslations } from "next-intl/server"
import { SubmitButton } from "@/components/submit-button"

import { Button } from "@/components/ui/button"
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
	searchParams: Promise<{ token?: string; email?: string }>
}) {
	const t = await getTranslations("auth.verifyEmail")
	const { token, email } = await searchParams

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
		<Card className="space-y-5 text-center">
			<h2 className="text-xl font-extrabold">{t("title")}</h2>
			<p className="text-sm">{t(outcome)}</p>

			{outcome === "verified" ? (
				<Link href="/" className="block">
					<Button className="w-full">sto.cash →</Button>
				</Link>
			) : (
				<form action={resendVerificationAction}>
					<input
						type="hidden"
						name="email"
						value={email ?? ""}
					/>
					<SubmitButton
						variant="outline"
						className="w-full"
					>
						{t("resend")}
					</SubmitButton>
				</form>
			)}
		</Card>
	)
}
