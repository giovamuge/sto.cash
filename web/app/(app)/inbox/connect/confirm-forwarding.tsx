import { getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"
import { Disclosure } from "@/components/ui/disclosure"

/**
 * Going on is the owner's word that Google's confirmation is done: nothing
 * on sto.cash's side can see it. So the button says what it declares, and
 * whose the responsibility is, before it is pressed — in one sentence each,
 * with the full wording a tap away — and it is the primary action of the
 * step, because it is the way forward.
 */
export async function ConfirmForwarding({
	next,
	label,
}: {
	next: string
	label: string
}) {
	const t = await getTranslations("connect.forward")

	return (
		<div className="flex flex-col items-start gap-3 border-t-2 border-ink pt-3 text-left">
			<p className="text-meta">{t("declare.short")}</p>
			<ButtonLink href={next} size="lg">
				{label} →
			</ButtonLink>
			<Disclosure
				title={
					<span className="text-meta">
						{t("declare.title")}
					</span>
				}
				className="w-full"
			>
				<div className="flex flex-col gap-2 pb-2">
					<p className="text-meta">{t("declare.what")}</p>
					<p className="text-meta">
						{t("declare.responsibility")}
					</p>
					<p className="text-meta text-ink-700">
						{t("provenLater")}
					</p>
				</div>
			</Disclosure>
		</div>
	)
}
