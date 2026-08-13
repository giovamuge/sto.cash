import { getTranslations } from "next-intl/server"

const LABELS: Record<string, string> = {
	google: "Google",
	github: "GitHub",
	apple: "Apple",
}

/**
 * Sign-in through an external provider is a plain link, not a fetch: the flow
 * is a redirect chain the browser must follow itself, and the API sets no
 * cookie we would need to intercept.
 */
export async function ProviderButtons({
	providers,
}: {
	providers: string[]
}) {
	if (providers.length === 0) {
		return null
	}

	const t = await getTranslations("auth.providers")

	return (
		<div className="space-y-3">
			<div className="flex items-center gap-3">
				<span className="h-0.5 flex-1 bg-black" />
				<span className="text-xs font-bold uppercase text-neutral-600">
					{t("divider")}
				</span>
				<span className="h-0.5 flex-1 bg-black" />
			</div>

			<div className="space-y-2">
				{providers.map((provider) => (
					<a
						key={provider}
						href={`/api/auth/${provider}`}
						className="tap-nbrtlsm flex h-10 w-full items-center justify-center border-2 border-black bg-white text-sm font-bold"
					>
						{t("continueWith", {
							provider: LABELS[provider] ?? provider,
						})}
					</a>
				))}
			</div>
		</div>
	)
}
