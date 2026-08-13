import { getRequestConfig } from "next-intl/server"
import { cookies } from "next/headers"

import { routing, type Locale } from "./routing"

export default getRequestConfig(async () => {
	const store = await cookies()
	const requested = store.get("NEXT_LOCALE")?.value

	const locale = routing.locales.includes(requested as Locale)
		? (requested as Locale)
		: routing.defaultLocale

	return {
		locale,
		messages: (await import(`../messages/${locale}.json`))
			.default,
	}
})
