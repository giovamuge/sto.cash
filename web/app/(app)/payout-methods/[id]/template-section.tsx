import { ActionForm } from "@/components/action-form"
import { getTranslations } from "next-intl/server"

import { EmptyState, SectionRow } from "@/components/ui/section-parts"
import { deleteTemplateAction } from "@/app/(app)/payout-methods/[id]/actions"
import { SubmitButton } from "@/components/submit-button"
import { TemplateForm } from "@/app/(app)/payout-methods/[id]/template-form"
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
	const t = await getTranslations("account.templates")
	const common = await getTranslations("common")

	return (
		<Section
			title={t("title").toUpperCase()}
			aside={
				<span className="font-medium text-ink-600">
					{templates.length}
				</span>
			}
		>
			<SectionRow as="p" className="text-xs text-ink-700">
				{t("hint")}
			</SectionRow>

			{templates.length === 0 ? (
				<EmptyState
					compact
					className="border-b border-paper-300"
				>
					{t("empty")}
				</EmptyState>
			) : (
				<ul>
					{templates.map((template) => (
						<SectionRow
							as="li"
							key={template.id}
							className="flex items-center justify-between gap-3 py-2.5 last:border-b"
						>
							<span className="text-xs font-bold">
								{template.name}
							</span>
							<ActionForm action={deleteTemplateAction}>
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
								<SubmitButton
									variant="ghost"
									size="xs"
									aria-label={common("named", {
										label: t("delete"),
										name: template.name,
									})}
								>
									{t("delete")}
								</SubmitButton>
							</ActionForm>
						</SectionRow>
					))}
				</ul>
			)}

			<TemplateForm sourceId={sourceId} />
		</Section>
	)
}
