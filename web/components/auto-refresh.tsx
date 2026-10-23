"use client"

import { useEffect } from "react"
import { useRouter } from "next/navigation"

/**
 * Re-renders the page from the server every few seconds while it is visible,
 * for a step that is waiting on something outside the browser — Google's
 * code arriving, a probe coming back. Paused in a background tab: nobody is
 * looking, and the next focus refreshes anyway.
 */
export function AutoRefresh({ seconds = 4 }: { seconds?: number }) {
	const router = useRouter()

	useEffect(() => {
		const tick = () => {
			if (document.visibilityState === "visible") {
				router.refresh()
			}
		}

		const timer = window.setInterval(tick, seconds * 1000)
		document.addEventListener("visibilitychange", tick)

		return () => {
			window.clearInterval(timer)
			document.removeEventListener("visibilitychange", tick)
		}
	}, [router, seconds])

	return null
}
