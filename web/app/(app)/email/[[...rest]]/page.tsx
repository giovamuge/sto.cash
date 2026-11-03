import { redirect } from "next/navigation"

/**
 * The connected emails used to be a section of their own. They are part of
 * the inbox now, so links already sent — "finish the setup", Google's return
 * from a direct connection — land at the same page under /inbox.
 */
export default async function LegacyEmailPage({
	params,
	searchParams,
}: {
	params: Promise<{ rest?: string[] }>
	searchParams: Promise<
		Record<string, string | string[] | undefined>
	>
}) {
	const { rest = [] } = await params
	const query = new URLSearchParams()
	for (const [key, value] of Object.entries(await searchParams)) {
		for (const item of [value ?? []].flat()) {
			query.append(key, item)
		}
	}

	const path = ["/inbox", ...rest.map(encodeURIComponent)].join("/")
	redirect(query.size > 0 ? `${path}?${query}` : path)
}
