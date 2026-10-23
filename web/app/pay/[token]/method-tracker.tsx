"use client"

import { useRef } from "react"

/**
 * Reports which method the payer chose, then gets out of the way.
 *
 * The report is fire-and-forget with `keepalive`, so it survives the
 * navigation that follows a PayPal or Satispay link — a normal fetch would be
 * cancelled as the page unloads. Nothing is awaited and nothing is rendered
 * from the result: if the call fails, the payer notices nothing, which is
 * correct. Analytics must never stand between someone and paying.
 *
 * A ref guards against double-reporting on the same view without introducing
 * state, so this component never re-renders.
 */
export function MethodTracker({
	token,
	method,
	href,
	label,
}: {
	token: string
	method: "SepaTransfer" | "PayPal" | "Satispay" | "Revolut"
	href?: string
	label?: string
}) {
	const reported = useRef(false)

	function report() {
		if (reported.current) {
			return
		}

		reported.current = true

		void fetch(`/api/pay/${encodeURIComponent(token)}/events`, {
			method: "POST",
			headers: { "Content-Type": "application/json" },
			body: JSON.stringify({ kind: "MethodSelected", method }),
			keepalive: true,
		}).catch(() => undefined)
	}

	if (!href) {
		// The bank-transfer panel is already on screen; there is nothing to
		// click, so selection is reported when the payer reaches for it.
		return (
			<span
				onPointerDown={report}
				className="sr-only"
				aria-hidden="true"
			/>
		)
	}

	return (
		<a
			href={href}
			target="_blank"
			rel="noopener noreferrer"
			onClick={report}
			className="cta flex h-11 w-full items-center justify-center rounded-full text-xs font-bold tracking-[0.04em] no-underline"
		>
			{label}
		</a>
	)
}
