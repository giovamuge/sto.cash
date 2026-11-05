import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { AuthForm } from "@/app/(auth)/auth-form"
import { signUpAction } from "@/app/(auth)/actions"
import { ProviderButtons } from "@/app/(auth)/provider-buttons"
import { Card } from "@/components/ui/card"
import { Field, Input } from "@/components/ui/field"
import { availableProviders } from "@/lib/api/auth"

export default async function SignUpPage() {
	const t = await getTranslations("auth.signUp")
	const common = await getTranslations("common")
	const providers = await availableProviders().catch(() => [])

	return (
		<Card className="space-y-5">
			<h2 className="text-display-xs font-bold tracking-display">
				{t("title")}
			</h2>

			<AuthForm action={signUpAction} submitLabel={t("submit")}>
				<Field label={t("email")} htmlFor="email">
					<Input
						id="email"
						name="email"
						type="email"
						autoComplete="email"
						required
					/>
				</Field>

				<Field
					label={t("password")}
					hint={t("passwordHint")}
					htmlFor="password"
				>
					<Input
						id="password"
						name="password"
						type="password"
						autoComplete="new-password"
						minLength={8}
						required
					/>
				</Field>

				<Field
					label={t("displayName")}
					htmlFor="displayName"
					optional={common("optional")}
				>
					<Input
						id="displayName"
						name="displayName"
						autoComplete="name"
					/>
				</Field>
			</AuthForm>

			<ProviderButtons providers={providers} />

			<p className="text-center text-sm">
				{t("hasAccount")}{" "}
				<Link href="/signin" className="font-bold underline decoration-2 underline-offset-[3px]">
					{t("signInLink")}
				</Link>
			</p>
		</Card>
	)
}
