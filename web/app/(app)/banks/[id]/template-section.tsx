import { getTranslations } from "next-intl/server"

import { deleteTemplateAction } from "@/app/(app)/banks/actions"
import { TemplateForm } from "@/app/(app)/banks/[id]/template-form"
import { Button } from "@/components/ui/button"
import { Card, CardTitle } from "@/components/ui/card"
import type { ExtractionTemplate } from "@/lib/api/types"

/**
 * Notification formats for one bank. A bank can send several structurally
 * different messages — an instant transfer does not look like a SEPA one — and
 * each template teaches the parser one of those shapes.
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
		<Card className="space-y-4">
			<CardTitle>{t("title")}</CardTitle>
			<p className="text-sm text-neutral-700">{t("hint")}</p>

			{templates.length === 0 ? (
				<p className="text-sm text-neutral-600">
					{t("empty")}
				</p>
			) : (
				<ul className="space-y-2">
					{templates.map((template) => (
						<li
							key={template.id}
							className="flex items-center justify-between gap-3 border-2 border-black bg-golden-bell-50 px-3 py-2"
						>
							<span className="text-sm font-semibold">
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
									size="sm"
								>
									{t("delete")}
								</Button>
							</form>
						</li>
					))}
				</ul>
			)}

			<TemplateForm sourceId={sourceId} />
		</Card>
	)
}
