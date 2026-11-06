"use client"

import { useRef } from "react"

import { buttonVariants } from "@/components/ui/button"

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
	children,
}: {
	token: string
	method: "SepaTransfer" | "PayPal" | "Satispay" | "Revolut"
	href?: string
	label?: string
	/** The bank-transfer details, for the variant with no link to follow. */
	children?: React.ReactNode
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
		// A bank transfer has no link to follow: the payer is choosing it
		// when they copy the IBAN or the causale. Every copy button inside
		// is a button, so a press with mouse, touch or keyboard reaches here
		// as a click. (It used to listen on a hidden, unpressable element,
		// and never reported anything.)
		return (
			<div
				onClick={report}
				className="flex w-full flex-col items-center gap-4"
			>
				{children}
			</div>
		)
	}

	return (
		<a
			href={href}
			target="_blank"
			rel="noopener noreferrer"
			onClick={report}
			className={`${buttonVariants({ size: "lg" })} w-full no-underline`}
		>
			{label}
		</a>
	)
}
