import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { Panel } from "@/app/(app)/payments/panel"
import { CopyText } from "@/components/copy-text"
import { textActionClasses } from "@/components/ui/form-rows"

/** The public address, ready to copy, and the way to its settings. */
export async function PersonalLink({ url }: { url: string }) {
	const t = await getTranslations("home")
	const common = await getTranslations("common")

	return (
		<Panel labelledBy="link-title">
			<div className="py-3">
				<h2 id="link-title" className="text-title font-bold">
					{t("linkTitle")}
				</h2>
			</div>
			<div className="flex flex-wrap items-center gap-x-4 gap-y-2 border-t-1.5 border-paper-300 py-3">
				<span className="min-w-0 flex-1 basis-56 break-all font-mono text-body font-bold">
					{url}
				</span>
				<span className="flex shrink-0 gap-x-4">
					<CopyText
						value={url}
						label={common("copy")}
						copiedLabel={common("copied")}
						accessibleLabel={t("copyLink")}
					/>
					<Link href="/link" className={textActionClasses}>
						{t("manage")} ›
					</Link>
				</span>
			</div>
		</Panel>
	)
}
