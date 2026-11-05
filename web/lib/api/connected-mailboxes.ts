import "server-only"

import { cache } from "react"

import { apiFetch, apiFetchPage } from "@/lib/api/client"
import { pageQuery } from "@/lib/api/paging"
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
 * One page of every mailbox's inbox together, newest first; `mailbox` narrows
 * it to one. The next page starts at `next`.
 */
export function listInbox({
	mailbox,
	cursor,
}: { mailbox?: string; cursor?: string } = {}) {
	return apiFetchPage<InboxEntry>(
		"/connected-mailboxes/inbox" + pageQuery({ mailbox }, cursor),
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

/**
 * Disconnects a mailbox read directly through Google: the grant is revoked at
 * Google and deleted here.
 */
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
