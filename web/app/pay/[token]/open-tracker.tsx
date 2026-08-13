"use client"

import { useEffect, useRef } from "react"

/**
 * Reports that the page was rendered — the one signal the owner most wants:
 * did the link I sent reach anyone.
 *
 * This is the app's only `useEffect`, and it earns it: "the page was seen" is
 * a browser fact the server cannot know, because a server render happens
 * whether or not a human ever looks at the result. The ref makes it fire once
 * even under Strict Mode's double invocation, which would otherwise record
 * every view twice in development.
 */
export function OpenTracker({ token }: { token: string }) {
	const reported = useRef(false)

	useEffect(() => {
		if (reported.current) {
			return
		}

		reported.current = true

		void fetch(`/api/pay/${encodeURIComponent(token)}/events`, {
			method: "POST",
			headers: { "Content-Type": "application/json" },
			body: JSON.stringify({ kind: "Opened" }),
			keepalive: true,
		}).catch(() => undefined)
	}, [token])

	return null
}
