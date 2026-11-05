import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import { path } from "@/lib/api/url"
import type {
	ExtractionTemplate,
	NotificationSource,
} from "@/lib/api/types"

/** Deduplicated per request — see the note on `listPayments`. */
export const listNotificationSources = cache(() =>
	apiFetch<NotificationSource[]>("/notification-sources"),
)

export function getNotificationSource(id: string) {
	return apiFetch<NotificationSource>(
		path`/notification-sources/${id}`,
	)
}

/** Takes a bank sender off its mailbox, with its templates. */
export function deleteNotificationSource(id: string) {
	return apiFetch<void>(path`/notification-sources/${id}`, {
		method: "DELETE",
	})
}

export function listTemplates(sourceId: string) {
	return apiFetch<ExtractionTemplate[]>(
		path`/notification-sources/${sourceId}/templates`,
	)
}

export function createTemplate(
	sourceId: string,
	input: { name: string; bodyText: string },
) {
	return apiFetch<ExtractionTemplate>(
		path`/notification-sources/${sourceId}/templates`,
		{ method: "POST", body: input },
	)
}

export function deleteTemplate(sourceId: string, templateId: string) {
	return apiFetch<void>(
		path`/notification-sources/${sourceId}/templates/${templateId}`,
		{ method: "DELETE" },
	)
}
