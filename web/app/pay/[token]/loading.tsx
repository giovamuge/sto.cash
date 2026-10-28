import { getTranslations } from "next-intl/server"

import { PublicSkeleton } from "@/components/ui/skeleton"

export default async function Loading() {
	const t = await getTranslations("common")

	return <PublicSkeleton label={t("loading")} />
}
