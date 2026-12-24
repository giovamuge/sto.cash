/** The inbox list narrowed to a view, one mailbox, or a later page. */
export function inboxUrl(next: {
	view?: string
	mailbox?: string
	cursor?: string
}): string {
	const query = new URLSearchParams()
	if (next.mailbox) {
		query.set("mailbox", next.mailbox)
	}
	if (next.view) {
		query.set("view", next.view)
	}
	if (next.cursor) {
		query.set("cursor", next.cursor)
	}
	const text = query.toString()
	return text ? `/inbox?${text}` : "/inbox"
}
