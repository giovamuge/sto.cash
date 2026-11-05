import { getOwnAvatar } from "@/lib/api/profile"
import { avatarResponse } from "@/lib/avatar-response"

/** The signed-in owner's own picture, for the link settings. */
export async function GET(request: Request) {
	return avatarResponse(request, await getOwnAvatar())
}
