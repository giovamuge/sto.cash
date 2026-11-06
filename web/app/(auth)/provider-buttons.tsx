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
		<div className="flex flex-col gap-3.5">
			<div className="flex items-center gap-2.5 text-xs text-ink-600">
				<span className="h-1.5 flex-1 border-t-1.5 border-paper-300" />
				<span>
					{t("divider")}
				</span>
				<span className="h-1.5 flex-1 border-t-1.5 border-paper-300" />
			</div>

			<div className="flex flex-col gap-3">
				{providers.map((provider) => (
					<a
						key={provider}
						href={`/api/auth/${provider}`}
						className="press flex min-h-12 w-full items-center justify-center rounded-button border-2 border-ink bg-paper-50 text-lead font-bold text-ink no-underline shadow-hard [--press:4px] hover:bg-paper-100 hover:text-ink active:shadow-none"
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
