import { ActionForm } from "@/components/action-form"
import { getTranslations } from "next-intl/server"

import { deleteTemplateAction } from "@/app/(app)/payout-methods/[id]/actions"
import { SubmitButton } from "@/components/submit-button"
import { TemplateForm } from "@/app/(app)/payout-methods/[id]/template-form"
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
		<div className="mt-5.5 border-t-2 border-ink pt-5.5">
			<h2 className="text-title font-bold">{t("title")}</h2>
			<p className="mt-0.5 max-w-[62ch] text-meta text-ink-600">
				{t("hint")}
			</p>

			{templates.length === 0 ? (
				<p className="mt-2 border-t-1.5 border-paper-300 py-3 text-meta text-ink-600">
					{t("empty")}
				</p>
			) : (
				<ul className="mt-2">
					{templates.map((template) => (
						<li
							key={template.id}
							className="flex items-center justify-between gap-3 border-t-1.5 border-paper-300 py-2.5"
						>
							<span className="text-meta font-bold">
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
									className="text-ember"
									aria-label={common("named", {
										label: t("delete"),
										name: template.name,
									})}
								>
									{t("delete")}
								</SubmitButton>
							</ActionForm>
						</li>
					))}
				</ul>
			)}

			<TemplateForm sourceId={sourceId} />
		</div>
	)
}
