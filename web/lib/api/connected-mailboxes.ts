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

export type DirectPreset = {
	host: string | null
	port: number | null
	appPasswordHelp: string | null
}

export type DirectStatus = {
	host: string
	username: string
	lastPolledAt: string | null
	lastError: string | null
	paused: boolean
}

export function getDirectPreset(address: string) {
	return apiFetch<DirectPreset>(
		`/connected-mailboxes/direct/preset?address=${encodeURIComponent(address)}`,
	)
}

/** Tests the login, then stores the app password encrypted. Never read back. */
export function connectDirect(input: {
	address: string
	password: string
	host?: string
}) {
	return apiFetch<ConnectedMailbox>("/connected-mailboxes/direct", {
		method: "POST",
		body: input,
	})
}

export function getDirectStatus(id: string) {
	return apiFetch<DirectStatus>(`/connected-mailboxes/${id}/direct`)
}

export function disconnectDirect(id: string) {
	return apiFetch<void>(`/connected-mailboxes/${id}/direct`, {
		method: "DELETE",
	})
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
