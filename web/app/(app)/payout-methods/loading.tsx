import { getTranslations } from "next-intl/server"

import { Bone } from "@/components/ui/skeleton"

/**
 * The accounts page, empty: the quick-add panel and the grid of tiles.
 */
export default async function Loading() {
	const t = await getTranslations("common")

	return (
		<div role="status" aria-busy="true">
			<span className="sr-only">{t("loading")}</span>
			<div className="space-y-3 border-b-2 border-ink bg-paper-50 px-6 py-4">
				<Bone className="h-8 w-56" />
				<Bone className="h-3 w-80 max-w-full" />
			</div>
			<div className="flex w-full max-w-[1000px] flex-col gap-4.5 p-6 pb-16">
				<div className="section-shell space-y-3 p-4">
					<Bone className="h-3 w-32" />
					<Bone className="h-10 w-full" />
				</div>
				<div className="section-shell">
					<div className="grid grid-cols-[repeat(auto-fill,minmax(240px,1fr))] gap-4.5 p-4.5">
						{Array.from({ length: 3 }, (_, index) => (
							<Bone
								key={index}
								className="min-h-37.5 rounded-card"
							/>
						))}
					</div>
				</div>
			</div>
		</div>
	)
}
