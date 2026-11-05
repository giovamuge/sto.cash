import "server-only"

import { redirect } from "next/navigation"

/**
 * Sends the owner back to the page they acted on, told that it did not work.
 * An action whose call failed used to swallow the error and carry on as if it
 * had worked — a mailbox "removed" that was still there, a test "sent" that a
 * rate limit refused. The page reads `failed` and says so.
 */
export function backWithFailure(path: string, reason = "1"): never {
	const separator = path.includes("?") ? "&" : "?"
	redirect(
		`${path}${separator}failed=${encodeURIComponent(reason)}`,
	)
}

/** Runs the call and reports whether it went through. */
export function succeeded(call: Promise<unknown>): Promise<boolean> {
	return call.then(
		() => true,
		() => false,
	)
}
