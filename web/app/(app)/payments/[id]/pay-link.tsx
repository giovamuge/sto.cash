import { getTranslations } from "next-intl/server"

import { PayLinkActions } from "@/app/(app)/payments/[id]/pay-link-actions"
import { renderLinkQrSvg } from "@/lib/pay/qr"

/**
 * The link to send, as the design draws it beside the facts: a QR for when the
 * payer is standing in front of you, the address in mono, and the ways it
 * leaves the console — copied, shared, previewed as the payer sees it.
 */
export async function PayLink({
	url,
	previewHref,
	subject,
	message,
}: {
	url: string
	/** Where the payer's own page lives, opened in a new tab. */
	previewHref: string
	subject: string
	message: string
}) {
	const t = await getTranslations("share")
	const p = await getTranslations("payments")
	const qr = await renderLinkQrSvg(url)

	return (
		<div className="flex flex-col gap-4 py-3 sm:flex-row sm:items-start">
			{qr ? (
				<div
					className="w-28 shrink-0 overflow-hidden rounded-tile border-2 border-ink bg-paper-50 [&_svg]:h-auto [&_svg]:w-full"
					aria-label={t("qr")}
					role="img"
					dangerouslySetInnerHTML={{ __html: qr }}
				/>
			) : null}
			<div className="flex min-w-0 flex-col gap-2">
				<h2 className="text-meta font-semibold text-ink-600">
					{p("payLink")}
				</h2>
				<p className="break-all font-mono text-meta font-bold">
					{url}
				</p>
				<PayLinkActions
					url={url}
					previewHref={previewHref}
					subject={subject}
					message={message}
					labels={{
						copy: t("copyLink"),
						copied: t("copied"),
						share: t("share"),
						whatsapp: t("whatsapp"),
						email: t("email"),
						preview: p("preview"),
					}}
				/>
				<p className="text-meta text-ink-600">
					{t("requestHint")}
				</p>
			</div>
		</div>
	)
}
