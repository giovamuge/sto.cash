import { getTranslations } from "next-intl/server"

import { deleteTemplateAction } from "@/app/(app)/banks/actions"
import { TemplateForm } from "@/app/(app)/banks/[id]/template-form"
import { Button } from "@/components/ui/button"
import { Section } from "@/components/ui/section"
import type { ExtractionTemplate } from "@/lib/api/types"

/**
 * Notification formats for one sender. A bank sends structurally different
 * messages — an instant transfer does not look like a SEPA one — and each
 * template teaches the parser one of those shapes.
 */
export async function TemplateSection({
	sourceId,
	templates,
}: {
	sourceId: string
	templates: ExtractionTemplate[]
}) {
	const t = await getTranslations("banks.templates")

	return (
		<Section
			title={t("title").toUpperCase()}
			aside={
				<span className="font-medium text-ink-600">
					{templates.length}
				</span>
			}
		>
			<p className="border-b border-paper-300 px-4 py-3 text-[11px] text-ink-700">
				{t("hint")}
			</p>

			{templates.length === 0 ? (
				<p className="border-b border-paper-300 px-4 py-6 text-center text-[11px] text-ink-600">
					{t("empty")}
				</p>
			) : (
				<ul>
					{templates.map((template) => (
						<li
							key={template.id}
							className="flex items-center justify-between gap-3 border-b border-paper-300 px-4 py-2.5"
						>
							<span className="text-xs font-bold">
								{template.name}
							</span>
							<form action={deleteTemplateAction}>
								<input
									type="hidden"
									name="sourceId"
									value={sourceId}
								/>
								<input
									type="hidden"
									name="templateId"
									value={template.id}
								/>
								<Button
									type="submit"
									variant="ghost"
									size="xs"
								>
									{t("delete")}
								</Button>
							</form>
						</li>
					))}
				</ul>
			)}

			<TemplateForm sourceId={sourceId} />
		</Section>
	)
}
