import { getSourceFilter } from "@/lib/api/notification-sources"

/**
 * The Gmail filter as a file. Gmail's "Import filters" takes an upload, not a
 * paste, so handing over a ready file removes the one step where people used
 * to copy XML into a text editor and save it with the wrong extension.
 */
export async function GET(
	_request: Request,
	{ params }: { params: Promise<{ id: string }> },
) {
	const { id } = await params

	let filter: string
	try {
		filter = await getSourceFilter(id)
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
