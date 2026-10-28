"use client"

import { RouteError } from "@/components/route-error"

/**
 * Everything outside the console — sign-in, a payment link, a profile — and
 * anything the console's own layout threw. No way into the console from here:
 * the reader may be a payer.
 */
export default function ErrorPage({ retry }: { retry: () => void }) {
	return (
		<main className="flex min-h-dvh items-center px-4">
			<RouteError retry={retry} />
		</main>
	)
}
