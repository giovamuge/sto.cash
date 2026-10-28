import { getTranslations } from "next-intl/server"

import { CardSkeleton } from "@/components/ui/skeleton"

export default async function Loading() {
	const t = await getTranslations("common")

	return <CardSkeleton label={t("loading")} />
}
