import { getTranslations } from "next-intl/server"

import { ShareActions } from "@/components/share/share-actions"
import { Section } from "@/components/ui/section"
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
	className,
}: {
	title: string
	url: string
	message: string
	subject: string
	hint?: string
	className?: string
}) {
	const t = await getTranslations("share")
	const qr = await renderLinkQrSvg(url)

	return (
		<Section title={title} className={className}>
			<div className="grid gap-5 p-4 sm:grid-cols-[1fr_auto]">
				<div className="flex min-w-0 flex-col gap-3">
					<a
						href={url}
						target="_blank"
						rel="noopener noreferrer"
						className="break-all font-mono text-lead font-bold text-ink underline decoration-2 underline-offset-4"
					>
						{url}
					</a>
					{hint ? (
						<p className="text-meta text-ink-600">
							{hint}
						</p>
					) : null}
					<div>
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
						className="mx-auto w-[150px] overflow-hidden rounded-tile border-2 border-ink bg-paper-50 [&_svg]:h-auto [&_svg]:w-full"
						aria-label={t("qr")}
						role="img"
						dangerouslySetInnerHTML={{ __html: qr }}
					/>
				) : null}
			</div>
		</Section>
	)
}
