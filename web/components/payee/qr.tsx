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
			<p className="flex h-[200px] w-[200px] items-center justify-center rounded-tile border-2 border-dashed border-paper-400 p-3 text-center text-xs text-ink-600">
				{caption}
			</p>
		)
	}

	return (
		// Inline SVG from our own server; nothing here is user-authored markup.
		<div
			className="rounded-tile border-2 border-ink bg-paper-50 p-1.5 [&>svg]:block [&>svg]:h-[184px] [&>svg]:w-[184px]"
			dangerouslySetInnerHTML={{ __html: svg }}
		/>
	)
}
