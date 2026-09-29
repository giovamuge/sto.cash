import { getTranslations } from "next-intl/server"

import { ShareActions } from "@/components/share/share-actions"
import { OutputSection } from "@/components/ui/section"
import { renderLinkQrSvg } from "@/lib/pay/qr"

/**
 * A link ready to send: the URL itself, the ways to send it, and a QR for
 * when the payer is standing in front of you. Used for payment requests and
 * for the public profile link alike, so both leave the console the same way.
 */
export async function SharePanel({
	title,
	url,
	message,
	subject,
	hint,
}: {
	title: string
	url: string
	message: string
	subject: string
	hint?: string
}) {
	const t = await getTranslations("share")
	const qr = await renderLinkQrSvg(url)

	return (
		<OutputSection title={title.toUpperCase()}>
			<div className="grid gap-5 p-4 sm:grid-cols-[1fr_auto]">
				<div className="flex min-w-0 flex-col gap-3">
					<a
						href={url}
						target="_blank"
						rel="noopener noreferrer"
						className="break-all font-mono text-[15px] font-bold text-honey"
					>
						{url}
					</a>
					{hint ? (
						<p className="text-[11px] text-paper-300">
							{hint}
						</p>
					) : null}
					<div className="rounded-[14px] bg-paper-50 p-3">
						<ShareActions
							url={url}
							message={message}
							subject={subject}
							labels={{
								copy: t("copyLink"),
								copied: t("copied"),
								share: t("share"),
								whatsapp: t("whatsapp"),
								email: t("email"),
							}}
						/>
					</div>
				</div>
				{qr ? (
					<div
						className="mx-auto w-[150px] overflow-hidden rounded-[14px] border-3 border-paper-100 bg-white [&_svg]:h-auto [&_svg]:w-full"
						aria-label={t("qr")}
						role="img"
						dangerouslySetInnerHTML={{ __html: qr }}
					/>
				) : null}
			</div>
		</OutputSection>
	)
}
