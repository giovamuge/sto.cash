import { getLocale, getTranslations } from "next-intl/server"

import { setLocaleAction } from "@/app/(app)/actions"
import { pillClasses, segmentedClasses } from "@/components/ui/pill"
import { routing } from "@/i18n/routing"

/**
 * The locale is a cookie, not a URL segment, so switching is a tiny Server
 * Action and a full page render. No client-side i18n bundle, no router
 * gymnastics — and a link a user shares opens in the reader's language, not
 * the sharer's.
 *
 * It is a segmented control; each language is named in itself, so a reader
 * who cannot read the current one can still find theirs.
 */
export async function LanguageSwitcher() {
	const current = await getLocale()
	const t = await getTranslations("common")

	return (
		<form
			action={setLocaleAction}
			role="group"
			aria-label={t("language")}
			className={segmentedClasses("gap-0.5 p-0.5")}
		>
			{routing.locales.map((locale) => {
				const named =
					new Intl.DisplayNames([locale], {
						type: "language",
					}).of(locale) ?? locale
				const name =
					named.charAt(0).toLocaleUpperCase(locale) +
					named.slice(1)

				return (
					<button
						key={locale}
						type="submit"
						name="locale"
						value={locale}
						lang={locale}
						aria-current={
							locale === current ? "true" : undefined
						}
						className={pillClasses({
							selected: locale === current,
							className: "rounded-row px-3 py-0.5",
						})}
					>
						{name}
					</button>
				)
			})}
		</form>
	)
}
