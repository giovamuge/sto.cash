import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { AuthForm } from "@/app/(auth)/auth-form"
import { signInAction } from "@/app/(auth)/actions"
import { Card } from "@/components/ui/card"
import { Field, Input } from "@/components/ui/field"
import { availableProviders } from "@/lib/api/auth"
import { ProviderButtons } from "@/app/(auth)/provider-buttons"

export default async function SignInPage({
	searchParams,
}: {
	searchParams: Promise<{ next?: string; deleted?: string }>
}) {
	const t = await getTranslations("auth.signIn")
	const { next, deleted } = await searchParams

	// A provider that is not configured is absent from this list, so the UI
	// only ever offers buttons that will actually work.
	const providers = await availableProviders().catch(() => [])

	return (
		<Card className="space-y-5">
			<h2 className="text-display-xs font-bold tracking-display">
				{t("title")}
			</h2>
			{deleted ? (
				<p
					role="status"
					className="rounded-tile border-2 border-ink bg-paper-200 p-3 text-sm"
				>
					{t("accountDeleted")}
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
						required
					/>
				</Field>

				<Field label={t("password")} htmlFor="password">
					<Input
						id="password"
						name="password"
						type="password"
						autoComplete="current-password"
						required
					/>
				</Field>
			</AuthForm>

			<ProviderButtons providers={providers} />

			<p className="text-center text-sm">
				{t("noAccount")}{" "}
				<Link href="/signup" className="font-bold underline decoration-2 underline-offset-[3px]">
					{t("signUpLink")}
				</Link>
			</p>
		</Card>
	)
}
