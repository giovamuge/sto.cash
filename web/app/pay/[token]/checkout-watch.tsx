"use client"

import { useRouter } from "next/navigation"
import { useEffect } from "react"

/** How often a waiting checkout asks again: well inside the payer rate limit. */
const REFRESH_MS = 20_000
/** Long enough to read "received", short enough not to wait for a click. */
const REDIRECT_MS = 4_000

/**
 * Hosted checkout's live status. While the transfer is awaited the page
 * re-renders on an interval (only while it is visible); once it is paid the
 * payer is sent back to the integrator's success URL. Browser facts both —
 * visibility and a timer — which is what earns the effect.
 */
export function CheckoutWatch({
	waiting,
	successUrl,
}: {
	waiting: boolean
	successUrl: string | null
}) {
	const router = useRouter()

	useEffect(() => {
		if (successUrl) {
			const timer = window.setTimeout(
				() => window.location.assign(successUrl),
				REDIRECT_MS,
			)
			return () => window.clearTimeout(timer)
		}
		if (!waiting) {
			return
		}

		const timer = window.setInterval(() => {
			if (document.visibilityState === "visible") {
				router.refresh()
			}
		}, REFRESH_MS)
		return () => window.clearInterval(timer)
	}, [router, successUrl, waiting])

	return null
}
