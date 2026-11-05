import { getTranslations } from "next-intl/server"

/**
 * The payer's version of "we cannot reach the service".
 *
 * Separate from the console's because it must not offer a way back into an
 * app the reader has no account for — the only useful instruction here is to
 * try the same link again later.
 */
export async function PayerServiceUnavailable() {
	const t = await getTranslations("common")

	return (
		<main className="flex min-h-dvh items-center justify-center px-4 py-8">
			<div className="w-full max-w-[520px] space-y-3 rounded-card border-2 border-ink bg-paper-50 p-6">
				<h1 className="text-callout font-extrabold">
					{t("unavailableTitle")}
				</h1>
				<p className="text-sm text-ink-700">
					{t("unavailableBody")}
				</p>
			</div>
		</main>
	)
}
