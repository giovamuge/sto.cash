import { getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"

/**
 * The way through a list the API pages: on to the page `next` starts, and back
 * to the newest once past the first. `href` builds the address for a cursor
 * (or none), keeping the page's other filters.
 */
export async function PageLinks({
	next,
	paged,
	href,
}: {
	/** Where the following page starts; null on the last one. */
	next: string | null
	/** Whether this page was reached with a cursor, so it is not the first. */
	paged: boolean
	href: (cursor?: string) => string
}) {
	const t = await getTranslations("common")

	if (!next && !paged) {
		return null
	}

	return (
		<nav className="flex flex-wrap gap-3" aria-label={t("older")}>
			{paged ? (
				<ButtonLink href={href()} variant="outline" size="sm">
					← {t("newest")}
				</ButtonLink>
			) : null}
			{next ? (
				<ButtonLink
					href={href(next)}
					variant="outline"
					size="sm"
				>
					{t("older")} →
				</ButtonLink>
			) : null}
		</nav>
	)
}
