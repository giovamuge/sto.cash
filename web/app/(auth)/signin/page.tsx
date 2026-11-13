import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { AuthForm } from "@/app/(auth)/auth-form"
import { signInAction } from "@/app/(auth)/actions"
import { AuthTitle } from "@/app/(auth)/auth-title"
import { PasswordField } from "@/app/(auth)/password-field"
import { ProviderButtons } from "@/app/(auth)/provider-buttons"
import { Card } from "@/components/ui/card"
import { Field, Input } from "@/components/ui/field"
import { availableProviders } from "@/lib/api/auth"

export default async function SignInPage({
	searchParams,
}: {
	searchParams: Promise<{
		next?: string
		deleted?: string
		reset?: string
	}>
}) {
	const t = await getTranslations("auth.signIn")
	const { next, deleted, reset } = await searchParams

	// A provider that is not configured is absent from this list, so the UI
	// only ever offers buttons that will actually work.
	const providers = await availableProviders().catch(() => [])

	return (
		<Card className="flex w-full max-w-[400px] flex-col gap-3.5 px-6 py-6.5">
			<AuthTitle title={t("title")} subtitle={t("subtitle")} />
			{deleted ? (
				<p
					role="status"
					className="rounded-tile border-2 border-ink bg-paper-200 p-3 text-body"
				>
					{t("accountDeleted")}
				</p>
			) : null}

			{reset ? (
				<p
					role="status"
					className="rounded-tile border-2 border-ink bg-paper-200 p-3 text-body"
				>
					{t("passwordReset")}
				</p>
			) : null}

			<AuthForm action={signInAction} submitLabel={t("submit")}>
				<input
					type="hidden"
					name="next"
					value={next ?? "/"}
				/>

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
					autoComplete="current-password"
					placeholder="••••••••"
				/>
			</AuthForm>

			<Link
				href="/forgot-password"
				className="text-center text-meta font-semibold text-ink-600 hover:text-ink"
			>
				{t("forgotPassword")}
			</Link>

			<ProviderButtons providers={providers} />
		</Card>
	)
}
