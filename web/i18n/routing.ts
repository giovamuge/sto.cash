import { defineRouting } from "next-intl/routing"

export const routing = defineRouting({
	locales: ["it", "en"],
	defaultLocale: "it",
	// No locale prefix in the URL: the language is a cookie, so a link a user
	// shares works the same for whoever opens it, in their own language.
	localePrefix: "never",
})

export type Locale = (typeof routing.locales)[number]
