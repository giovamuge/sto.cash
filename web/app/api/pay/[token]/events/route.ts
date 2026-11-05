import { NextResponse, type NextRequest } from "next/server"
import { callerHeaders } from "@/lib/api/caller"

/**
 * Forwards a payer's event to the API.
 *
 * It exists because the browser never contacts the API directly — on a VPS
 * only this service is published. The body is not trusted or reshaped here:
 * the API validates the kind and the method, and refuses anything it does not
 * recognise, so this stays a pipe rather than a second place the rules live.
 */
const API_URL = process.env.STOCASH_API_URL ?? "http://localhost:5145"

export async function POST(
	request: NextRequest,
	{ params }: { params: Promise<{ token: string }> },
) {
	const { token } = await params

	const response = await fetch(
		`${API_URL}/pay/${encodeURIComponent(token)}/events`,
		{
			method: "POST",
			headers: {
				...(await callerHeaders()),
				"Content-Type": "application/json",
			},
			body: await request.text(),
			cache: "no-store",
		},
	)

	// The payer sees nothing either way; the status is passed through so a
	// rate-limited or unknown token is visible in the network tab rather than
	// silently succeeding.
	return new NextResponse(null, { status: response.status })
}
