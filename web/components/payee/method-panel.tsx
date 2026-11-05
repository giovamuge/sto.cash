import { Qr } from "@/components/payee/qr"

/**
 * One way to pay, as a panel under the method tabs: the code to scan, then
 * whatever the method needs the payer to read or press. The bank transfer and
 * the handle-based methods share this frame, so the two read as one design.
 */
export function MethodPanel({
	qr,
	caption,
	children,
}: {
	/** The inline SVG, or null when the payload cannot be encoded. */
	qr: string | null
	/** Said in place of the code when there is none. */
	caption: string
	children: React.ReactNode
}) {
	return (
		<section className="section-shell flex flex-col items-center gap-4 p-5">
			<Qr svg={qr} caption={caption} />
			{children}
		</section>
	)
}
