/**
 * The scannable square, or an honest note when there is nothing to encode.
 * Rendered from an SVG string our own server produced — nothing here is
 * user-authored markup.
 */
export function Qr({
	svg,
	caption,
}: {
	svg: string | null
	caption: string
}) {
	if (!svg) {
		return (
			<p className="flex h-[120px] w-[120px] shrink-0 items-center justify-center rounded-tile border-2 border-dashed border-paper-400 p-2 text-center text-meta text-ink-600">
				{caption}
			</p>
		)
	}

	return (
		// Inline SVG from our own server; nothing here is user-authored markup.
		<div
			className="shrink-0 overflow-hidden rounded-tile border-2 border-ink bg-paper-50 [&>svg]:block [&>svg]:h-[120px] [&>svg]:w-[120px]"
			dangerouslySetInnerHTML={{ __html: svg }}
		/>
	)
}
