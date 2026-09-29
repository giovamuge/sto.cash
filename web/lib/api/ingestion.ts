import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"

export type IngestionStatus = {
	/** Null before any mailbox has been polled. */
	lastIngestedAt: string | null
	/** Cloud needs a forwarding filter; SelfHosted reads its own mailbox. */
	deploymentMode: "Cloud" | "SelfHosted"
}

/**
 * Read once per request: the header renders on every page, and a heartbeat is
 * not worth a second round trip to the API within one render.
 *
 * Failure is swallowed on purpose. This is a status ornament — if the call
 * fails, the page still has to render the payments the user came for, so an
 * unknown heartbeat is shown instead of an error page.
 */
export const getIngestionStatus = cache(
	async (): Promise<IngestionStatus> => {
		try {
			return await apiFetch<IngestionStatus>(
				"/ingestion/status",
			)
		} catch {
			return { lastIngestedAt: null, deploymentMode: "Cloud" }
		}
	},
)
