import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import type {
	CreateNotificationSourceInput,
	ExtractionTemplate,
	NotificationSource,
} from "@/lib/api/types"

/** Deduplicated per request — see the note on `listPayments`. */
export const listNotificationSources = cache(() =>
	apiFetch<NotificationSource[]>("/notification-sources"),
)

export function getNotificationSource(id: string) {
	return apiFetch<NotificationSource>(`/notification-sources/${id}`)
}

export function createNotificationSource(
	input: CreateNotificationSourceInput,
) {
	return apiFetch<NotificationSource>("/notification-sources", {
		method: "POST",
		body: input,
	})
}

/**
 * "I have installed the filter — send the probe." Deliberately not part of
 * creating the source: at that point no filter exists to forward the probe, so
 * sending it then guaranteed it never came back. Every call mints a fresh
 * code, so this is also the retry when a filter turns out to be wrong.
 */
export function sendSourceProbe(id: string) {
	return apiFetch<NotificationSource>(
		`/notification-sources/${id}/send-probe`,
		{ method: "POST" },
	)
}

/**
 * The importable mailbox rule for this source. It is served as text — Atom XML
 * for Gmail, a Sieve script, or plain instructions — so it is fetched as a
 * string rather than parsed.
 */
export async function getSourceFilter(id: string): Promise<string> {
	return apiFetch<string>(`/notification-sources/${id}/filter`)
}

/** Takes a bank off its mailbox, with its templates. */
export function deleteNotificationSource(id: string) {
	return apiFetch<void>(`/notification-sources/${id}`, {
		method: "DELETE",
	})
}

export function listTemplates(sourceId: string) {
	return apiFetch<ExtractionTemplate[]>(
		`/notification-sources/${sourceId}/templates`,
	)
}

export function createTemplate(
	sourceId: string,
	input: { name: string; bodyText: string },
) {
	return apiFetch<ExtractionTemplate>(
		`/notification-sources/${sourceId}/templates`,
		{ method: "POST", body: input },
	)
}

export function deleteTemplate(sourceId: string, templateId: string) {
	return apiFetch<void>(
		`/notification-sources/${sourceId}/templates/${templateId}`,
		{ method: "DELETE" },
	)
}
