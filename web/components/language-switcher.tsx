import { getLocale } from "next-intl/server"

import { setLocaleAction } from "@/app/(app)/actions"
import { routing } from "@/i18n/routing"

/**
 * The locale is a cookie, not a URL segment, so switching is a tiny Server
 * Action and a full page render. No client-side i18n bundle, no router
 * gymnastics — and a link a user shares opens in the reader's language, not
 * the sharer's.
 */
export async function LanguageSwitcher() {
	const current = await getLocale()

	return (
		<form action={setLocaleAction} className="flex gap-1">
			{routing.locales.map((locale) => (
				<button
					key={locale}
					type="submit"
					name="locale"
					value={locale}
					aria-current={
						locale === current ? "true" : undefined
					}
					className={
						locale === current
							? "rounded-full border-2 border-ink bg-honey px-2 py-0.5 text-xs font-bold uppercase"
							: "rounded-full border-2 border-transparent px-2 py-0.5 text-xs font-bold uppercase text-ink-600 hover:border-ink"
					}
				>
					{locale}
				</button>
			))}
		</form>
	)
}
