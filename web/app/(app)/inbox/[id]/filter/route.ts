import { getMailboxFilter } from "@/lib/api/connected-mailboxes"

/**
 * The email's Gmail filter — every bank on it in one rule — as a file. Gmail's
 * "Import filters" takes an upload, not a paste.
 */
export async function GET(
	_request: Request,
	{ params }: { params: Promise<{ id: string }> },
) {
	const { id } = await params

	let filter: string
	try {
		filter = await getMailboxFilter(id)
	} catch {
		return new Response(null, { status: 404 })
	}

	return new Response(filter, {
		headers: {
			"Content-Type": "application/xml; charset=utf-8",
			"Content-Disposition":
				'attachment; filename="stocash-filter.xml"',
			"Cache-Control": "no-store",
		},
	})
}
