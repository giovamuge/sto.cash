import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import type { ConnectedMailbox, FilterFormat } from "@/lib/api/types"

/** Deduplicated per request — see the note on `listPayments`. */
export const listConnectedMailboxes = cache(() =>
	apiFetch<ConnectedMailbox[]>("/connected-mailboxes"),
)

export function getConnectedMailbox(id: string) {
	return apiFetch<ConnectedMailbox>(`/connected-mailboxes/${id}`)
}

/**
 * Idempotent per (owner, address): asking twice for the same inbox returns the
 * mailbox that already exists rather than issuing a second ingest address for
 * it. So a caller that only knows the address can call this unconditionally.
 */
export function connectMailbox(input: {
	address: string
	provider: FilterFormat
}) {
	return apiFetch<ConnectedMailbox>("/connected-mailboxes", {
		method: "POST",
		body: input,
	})
}
