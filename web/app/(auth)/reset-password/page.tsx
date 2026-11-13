import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { AuthForm } from "@/app/(auth)/auth-form"
import { resetPasswordAction } from "@/app/(auth)/actions"
import { AuthTitle } from "@/app/(auth)/auth-title"
import { PasswordField } from "@/app/(auth)/password-field"
import { Card } from "@/components/ui/card"

/**
 * Where the emailed link lands: one field, the new password. The token rides
 * in a hidden input and is judged by the API on submit — nothing here says
 * whether it is still good before the owner has typed anything.
 */
export default async function ResetPasswordPage({
	searchParams,
}: {
	searchParams: Promise<{ token?: string }>
}) {
	const t = await getTranslations("auth.resetPassword")
	const { token } = await searchParams

	return (
		<Card className="flex w-full max-w-[400px] flex-col gap-3.5 px-6 py-6.5">
			<AuthTitle
				title={t("title")}
				subtitle={token ? t("subtitle") : t("invalid")}
			/>

			{token ? (
				<AuthForm
					action={resetPasswordAction}
					submitLabel={t("submit")}
				>
					<input type="hidden" name="token" value={token} />
					<PasswordField
						label={t("password")}
						autoComplete="new-password"
						placeholder={t("passwordHint")}
						minLength={8}
					/>
				</AuthForm>
			) : null}

			<Link
				href="/forgot-password"
				className="text-center text-meta font-semibold text-ink-600 hover:text-ink"
			>
				{t("askAgain")}
			</Link>
		</Card>
	)
}
