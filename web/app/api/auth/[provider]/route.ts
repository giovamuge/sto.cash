import { NextResponse, type NextRequest } from "next/server"

import { callerHeaders } from "@/lib/api/caller"
import { apiUrl, path } from "@/lib/api/url"

/**
 * Starts an external sign-in.
 *
 * The API's own start endpoint answers with a 302 to the provider, but the
 * browser never talks to the API directly — on a small VPS only this service
 * is exposed. So the redirect is followed *manually* here: the server asks the
 * API where to send the user and then sends them there itself. The API stays
 * private and the browser only ever sees two hosts, this one and the provider.
 */
export async function GET(
	_request: NextRequest,
	{ params }: { params: Promise<{ provider: string }> },
) {
	const { provider } = await params

	const response = await fetch(
		apiUrl(path`/auth/${provider}/start`),
		{
			headers: await callerHeaders(),
			redirect: "manual",
			cache: "no-store",
		},
	)

	const location = response.headers.get("location")

	if (!location) {
		// The provider is not configured in this deployment, or the slug is
		// unknown. Either way there is nowhere to send the user.
		return NextResponse.redirect(
			new URL("/signin?error=provider", process.env.PUBLIC_URL),
		)
	}

	return NextResponse.redirect(location)
}
