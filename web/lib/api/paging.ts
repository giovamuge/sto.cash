/** How many rows a list page asks for; the API caps it at 200. */
export const PAGE_SIZE = 50

/** `?limit=…&cursor=…` for one page of a list, plus any other filters. */
export function pageQuery(
	params: Record<string, string | undefined>,
	cursor?: string,
	limit: number = PAGE_SIZE,
): string {
	const query = new URLSearchParams()
	for (const [key, value] of Object.entries(params)) {
		if (value) {
			query.set(key, value)
		}
	}
	query.set("limit", String(limit))
	if (cursor) {
		query.set("cursor", cursor)
	}
	return `?${query.toString()}`
}
