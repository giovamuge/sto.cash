import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { AuthForm } from "@/app/(auth)/auth-form"
import { forgotPasswordAction } from "@/app/(auth)/actions"
import { AuthTitle } from "@/app/(auth)/auth-title"
import { Card } from "@/components/ui/card"
import { Field, Input } from "@/components/ui/field"

/**
 * Asking for a reset link, and the "check your inbox" screen after it. The
 * second one reads the same for every address, registered or not.
 */
export default async function ForgotPasswordPage({
	searchParams,
}: {
	searchParams: Promise<{ sent?: string }>
}) {
	const t = await getTranslations("auth.forgotPassword")
	const { sent } = await searchParams

	return (
		<Card className="flex w-full max-w-[400px] flex-col gap-3.5 px-6 py-6.5">
			<AuthTitle
				title={t("title")}
				subtitle={sent ? t("sent") : t("subtitle")}
			/>

			{sent ? null : (
				<AuthForm
					action={forgotPasswordAction}
					submitLabel={t("submit")}
				>
					<Field label={t("email")} htmlFor="email">
						<Input
							id="email"
							name="email"
							type="email"
							autoComplete="email"
							placeholder={t("emailPlaceholder")}
							required
						/>
					</Field>
				</AuthForm>
			)}

			<Link
				href="/signin"
				className="text-center text-meta font-semibold text-ink-600 hover:text-ink"
			>
				{t("backToSignIn")}
			</Link>
		</Card>
	)
}
