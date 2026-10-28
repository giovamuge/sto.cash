import * as React from "react"

/**
 * The two pieces every payment method panel is built from. They live here
 * rather than beside one of the panels because both the bank transfer and the
 * handle-based methods use them, and the whole point is that the two read as
 * one design rather than as a QR and an afterthought.
 */

/** The scannable square, or an honest note when there is nothing to encode. */
export function Qr({
	svg,
	caption,
}: {
	svg: string | null
	caption: string
}) {
	if (!svg) {
		return (
			<p className="flex h-[200px] w-[200px] items-center justify-center rounded-tile border-3 border-dashed border-paper-400 p-3 text-center text-xs text-ink-600">
				{caption}
			</p>
		)
	}

	return (
		// Inline SVG from our own server; nothing here is user-authored markup.
		<div
			className="rounded-tile border-3 border-ink bg-paper-50 p-1.5 [&>svg]:block [&>svg]:h-[184px] [&>svg]:w-[184px]"
			dangerouslySetInnerHTML={{ __html: svg }}
		/>
	)
}

/**
 * label / value / action, on the design's three-column rhythm. The action is
 * its own grid cell rather than part of the value, so the copy buttons line up
 * down the right edge whatever the values beside them are.
 *
 * `stacked` puts the label above and gives the value the full width: for an
 * IBAN, which must be read whole — truncated, it is the one value on the page
 * a payer cannot use.
 */
export function DetailRow({
	label,
	value,
	action,
	mono,
	stacked,
}: {
	label: string
	value: React.ReactNode
	action?: React.ReactNode
	mono?: boolean
	stacked?: boolean
}) {
	if (stacked) {
		return (
			<div className="flex flex-col gap-1 py-2">
				<dt className="micro-label">{label}</dt>
				<dd className="flex items-center gap-3">
					<span
						className={
							mono
								? "min-w-0 flex-1 break-words font-mono text-body leading-snug"
								: "min-w-0 flex-1 break-words text-sm"
						}
					>
						{value}
					</span>
					{action}
				</dd>
			</div>
		)
	}

	// The action sits inside the <dd>, which a <dl> group requires; the <dd>
	// fills its column, so the copy buttons still line up on the right edge.
	return (
		<div className="grid grid-cols-[92px_minmax(0,1fr)] items-center gap-3 py-2 text-sm">
			<dt className="micro-label">{label}</dt>
			<dd className="flex min-w-0 items-center gap-3">
				<span
					className={
						mono
							? "min-w-0 flex-1 truncate font-mono"
							: "min-w-0 flex-1 truncate"
					}
				>
					{value}
				</span>
				{action}
			</dd>
		</div>
	)
}
