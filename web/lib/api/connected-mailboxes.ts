import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import { path } from "@/lib/api/url"
import type {
	ConnectedMailbox,
	FilterFormat,
	InboxEntry,
} from "@/lib/api/types"

/** Deduplicated per request — see the note on `listPayments`. */
export const listConnectedMailboxes = cache(() =>
	apiFetch<ConnectedMailbox[]>("/connected-mailboxes"),
)

export function getConnectedMailbox(id: string) {
	return apiFetch<ConnectedMailbox>(
		path`/connected-mailboxes/${id}`,
	)
}

/** What reached the mailbox's ingest address, newest first. */
export function getMailboxInbox(id: string) {
	return apiFetch<InboxEntry[]>(
		path`/connected-mailboxes/${id}/inbox`,
	)
}

/**
 * A generated rule for every bank on the mailbox, as text: Atom XML for Gmail,
 * a Sieve script, or plain instructions. Optional — the owner may write their
 * filter by hand. 409 while the mailbox has no bank.
 */
export function getMailboxFilter(id: string) {
	return apiFetch<string>(path`/connected-mailboxes/${id}/filter`)
}

/**
 * Removes a forwarding mailbox with its banks and inbox; payments stay. The
 * owner's own forwarding and filter are theirs to delete — StoCash cannot.
 */
export function deleteMailbox(id: string) {
	return apiFetch<void>(path`/connected-mailboxes/${id}`, {
		method: "DELETE",
	})
}

/** A directly connected Gmail inbox: which Google account granted read access. */
export type DirectStatus = {
	accountEmail: string
	lastPolledAt: string | null
	lastError: string | null
	paused: boolean
}

/**
 * Google's consent page for read-only Gmail access. The browser is sent there;
 * Google sends it back to `/mailboxes/google/callback`. No password is ever
 * typed into sto.cash.
 */
export function authorizeGmail(input: {
	returnUrl: string
	loginHint?: string
}) {
	return apiFetch<{ url: string }>(
		"/connected-mailboxes/gmail/authorize",
		{
			method: "POST",
			body: input,
		},
	)
}

export function getDirectStatus(id: string) {
	return apiFetch<DirectStatus>(
		path`/connected-mailboxes/${id}/direct`,
	)
}

export function disconnectDirect(id: string) {
	return apiFetch<void>(path`/connected-mailboxes/${id}/direct`, {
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

/**
 * "My filter is in place." Mails the probe that must come back through the
 * owner's own filter. Every call mints a fresh code, so it is also the retry.
 */
export function sendMailboxProbe(id: string) {
	return apiFetch<ConnectedMailbox>(
		path`/connected-mailboxes/${id}/send-probe`,
		{ method: "POST" },
	)
}

/** The words the owner's filter looks for; empty means the marker. */
export function setProbeKeywords(
	id: string,
	keywords: readonly string[],
) {
	return apiFetch<ConnectedMailbox>(
		path`/connected-mailboxes/${id}/probe-keywords`,
		{ method: "PUT", body: { keywords } },
	)
}
