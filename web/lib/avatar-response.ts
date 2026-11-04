import "server-only"

import { createHash } from "node:crypto"

/**
 * A profile picture as an image response. The bytes used to be inlined as a
 * data URL in the page, which put them in the HTML and again in the RSC
 * payload on every render; served here, the browser fetches them once and
 * revalidates with the content hash, so an unchanged picture costs a 304.
 *
 * `private`: the picture of a page behind a code must not sit in a shared
 * cache, and a cached copy must still ask whether it changed.
 */
export function avatarResponse(
	request: Request,
	image: { data: Uint8Array; type: string } | null,
): Response {
	if (!image) {
		return new Response(null, { status: 404 })
	}

	const etag = `"${createHash("sha1").update(image.data).digest("base64url")}"`
	const headers = {
		ETag: etag,
		"Cache-Control": "private, no-cache",
	}

	if (request.headers.get("if-none-match") === etag) {
		return new Response(null, { status: 304, headers })
	}

	return new Response(new Uint8Array(image.data), {
		headers: {
			...headers,
			"Content-Type": image.type,
			"X-Content-Type-Options": "nosniff",
		},
	})
}
