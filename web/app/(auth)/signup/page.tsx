import { getTranslations } from "next-intl/server"

import { AuthForm } from "@/app/(auth)/auth-form"
import { signUpAction } from "@/app/(auth)/actions"
import { AuthTitle } from "@/app/(auth)/auth-title"
import { PasswordField } from "@/app/(auth)/password-field"
import { ProviderButtons } from "@/app/(auth)/provider-buttons"
import { Card } from "@/components/ui/card"
import { Field, Input } from "@/components/ui/field"
import { availableProviders } from "@/lib/api/auth"

export default async function SignUpPage() {
	const t = await getTranslations("auth.signUp")
	const common = await getTranslations("common")
	const providers = await availableProviders().catch(() => [])

	return (
		<Card className="flex w-full max-w-[440px] flex-col gap-3.5 px-6 py-6.5">
			<AuthTitle title={t("title")} subtitle={t("subtitle")} />

			<AuthForm action={signUpAction} submitLabel={t("submit")}>
				<Field
					label={t("displayName")}
					htmlFor="displayName"
					optional={common("optional")}
				>
					<Input
						id="displayName"
						name="displayName"
						autoComplete="name"
						placeholder={t("displayNamePlaceholder")}
					/>
				</Field>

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

				<PasswordField
					label={t("password")}
					autoComplete="new-password"
					placeholder={t("passwordHint")}
					minLength={8}
				/>
			</AuthForm>

			<ProviderButtons providers={providers} />
		</Card>
	)
}
