import { getTranslations } from "next-intl/server"

/**
 * A section whose data could not be read. Said as such: shown as an empty
 * list, a failed call reads as "nothing happened", which is a different and
 * wrong answer.
 */
export async function LoadFailed() {
	const t = await getTranslations("common")

	return (
		<p
			role="status"
			className="px-4 py-6 text-center text-meta text-ink-700"
		>
			{t("sectionUnavailable")}
		</p>
	)
}
