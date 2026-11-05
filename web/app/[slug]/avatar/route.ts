import { cookies } from "next/headers"

import {
	getPublicAvatar,
	profileCookieName,
} from "@/lib/api/public-profile"
import { avatarResponse } from "@/lib/avatar-response"

/**
 * The picture on sto.cash/{slug}. Read with the same code the page was
 * unlocked with: an <img> cannot send the access header, this route can.
 */
export async function GET(
	request: Request,
	{ params }: { params: Promise<{ slug: string }> },
) {
	const slug = (await params).slug.toLowerCase()
	const token = (await cookies()).get(
		profileCookieName(slug),
	)?.value

	return avatarResponse(request, await getPublicAvatar(slug, token))
}
