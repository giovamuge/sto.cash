"use client"

import { useSyncExternalStore } from "react"

import { CopyButton } from "@/components/copy-button"
import { Button, ButtonLink } from "@/components/ui/button"

/**
 * The ways a link leaves the console: copied, handed to the phone's own share
 * sheet, or sent straight into WhatsApp or an email.
 *
 * The share sheet is offered only where the browser has one, which is decided
 * after hydration — the server cannot know, and rendering a button that does
 * nothing on desktop would be worse than rendering it late.
 */
export function ShareActions({
	url,
	message,
	subject,
	labels,
}: {
	url: string
	/** The sentence sent along with the link, already localised. */
	message: string
	subject: string
	labels: {
		copy: string
		copied: string
		share: string
		whatsapp: string
		email: string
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
		<div className="flex flex-wrap gap-2">
			<CopyButton
				value={url}
				label={labels.copy}
				copiedLabel={labels.copied}
				variant="cta"
				size="default"
			/>
			{canShare ? (
				<Button
					type="button"
					variant="share"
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
			<ButtonLink
				href={`https://wa.me/?text=${encodeURIComponent(text)}`}
				target="_blank"
				rel="noopener noreferrer"
				variant="outline"
			>
				{labels.whatsapp}
			</ButtonLink>
			<ButtonLink
				href={`mailto:?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(text)}`}
				variant="outline"
			>
				{labels.email}
			</ButtonLink>
		</div>
	)
}

function noop() {
	return () => undefined
}
