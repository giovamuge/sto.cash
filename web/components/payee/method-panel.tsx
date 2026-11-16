import { Qr } from "@/components/payee/qr"

/**
 * One way to pay, as the white section under the method tabs: the code to scan
 * with a line saying how to use it, then whatever the method needs the payer
 * to read or press, and last the one instruction that must not be missed,
 * under a 2px rule. The bank transfer and the handle-based methods share this
 * frame, so the two read as one design.
 */
export function MethodPanel({
	qr,
	caption,
	hint,
	note,
	children,
}: {
	/** The inline SVG, or null when the payload cannot be encoded. */
	qr: string | null
	/** Said in place of the code when there is none. */
	caption: string
	/** Beside the code: how to use it. */
	hint: string
	/** After everything else: the instruction to follow. */
	note?: string
	children: React.ReactNode
}) {
	return (
		<section className="section-shell flex flex-col gap-4 p-5">
			<div className="flex items-center gap-4">
				<Qr svg={qr} caption={caption} />
				<p className="text-meta text-ink-700 text-pretty">
					{hint}
				</p>
			</div>
			{children}
			{note ? (
				<p className="border-t-2 border-ink pt-3 text-meta font-semibold text-pretty">
					{note}
				</p>
			) : null}
		</section>
	)
}
