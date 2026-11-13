"use client"

import { useSyncExternalStore } from "react"

import { CopyButton } from "@/components/copy-button"
import { Button, ButtonLink } from "@/components/ui/button"

function noop() {
	return () => undefined
}

/**
 * The ways a payment link leaves the console. One of them is loud (honey,
 * hard shadow): the phone's share sheet where the browser has one — that is
 * how a link is sent from a phone — and copying everywhere else. The rest are
 * the design's underlined text links. Whether there is a share sheet is known
 * only after hydration — rendering a button that does nothing on desktop
 * would be worse than rendering it late.
 */
export function PayLinkActions({
	url,
	previewHref,
	subject,
	message,
	labels,
}: {
	url: string
	previewHref: string
	subject: string
	/** The sentence sent along with the link, already localised. */
	message: string
	labels: {
		copy: string
		copied: string
		share: string
		whatsapp: string
		email: string
		preview: string
	}
}) {
	const canShare = useSyncExternalStore(
		noop,
		() =>
			typeof navigator !== "undefined" && "share" in navigator,
		() => false,
	)
	const text = `${message} ${url}`

	return (
		<div className="flex flex-wrap items-center gap-x-3.5 gap-y-2">
			{canShare ? (
				<Button
					type="button"
					variant="cta"
					size="sm"
					onClick={() =>
						navigator
							.share({
								title: subject,
								text: message,
								url,
							})
							.catch(() => undefined)
					}
				>
					{labels.share}
				</Button>
			) : null}
			<CopyButton
				value={url}
				label={labels.copy}
				copiedLabel={labels.copied}
				variant={canShare ? "ghost" : "cta"}
				size="sm"
			/>
			<ButtonLink
				href={`https://wa.me/?text=${encodeURIComponent(text)}`}
				target="_blank"
				rel="noopener noreferrer"
				variant="ghost"
				size="sm"
			>
				{labels.whatsapp}
			</ButtonLink>
			<ButtonLink
				href={`mailto:?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(text)}`}
				variant="ghost"
				size="sm"
			>
				{labels.email}
			</ButtonLink>
			<ButtonLink
				href={previewHref}
				target="_blank"
				rel="noopener noreferrer"
				variant="ghost"
				size="sm"
			>
				{labels.preview} ↗
			</ButtonLink>
		</div>
	)
}
