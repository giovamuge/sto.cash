import { getTranslations } from "next-intl/server"

import { AutoRefresh } from "@/components/auto-refresh"

/**
 * The payer's version of "we cannot reach the service".
 *
 * Separate from the console's because it must not offer a way back into an
 * app the reader has no account for — the only useful instruction here is to
 * try the same link again later. It also tries by itself, so a payer who was
 * waiting for the confirmation still sees it.
 */
export async function PayerServiceUnavailable() {
	const t = await getTranslations("common")

	return (
		<main className="flex min-h-dvh items-center justify-center px-4 py-8">
			<div className="w-full max-w-[520px] space-y-3 section-shell p-6">
				<h1 className="text-callout font-bold">
					{t("unavailableTitle")}
				</h1>
				<p className="text-sm text-ink-700">
					{t("unavailableBody")}
				</p>
				<AutoRefresh seconds={20} />
			</div>
		</main>
	)
}
