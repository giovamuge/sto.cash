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
			<p className="flex h-[160px] w-[160px] items-center justify-center rounded-tile border-2 border-dashed border-paper-400 p-3 text-center text-meta text-ink-600">
				{caption}
			</p>
		)
	}

	return (
		// Inline SVG from our own server; nothing here is user-authored markup.
		<div
			className="rounded-tile border-2 border-ink bg-paper-50 p-2 [&>svg]:block [&>svg]:h-[160px] [&>svg]:w-[160px]"
			dangerouslySetInnerHTML={{ __html: svg }}
		/>
	)
}
