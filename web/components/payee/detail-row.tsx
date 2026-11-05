import * as React from "react"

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
			<div className="flex flex-col gap-1 py-3">
				<dt className="text-meta text-ink-600">{label}</dt>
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
		<div className="grid grid-cols-[96px_minmax(0,1fr)] items-center gap-3 py-3 text-body">
			<dt className="text-meta text-ink-600">{label}</dt>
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

/** The rows of one method panel: a divided list of label / value / action. */
export function DetailList({
	children,
}: {
	children: React.ReactNode
}) {
	return (
		<dl className="flex w-full flex-col divide-y-1.5 divide-paper-300">
			{children}
		</dl>
	)
}
