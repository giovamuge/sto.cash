import { redirect } from "next/navigation"

import { getNotificationSource } from "@/lib/api/notification-sources"

type Params = { mailbox?: string; source?: string; account?: string }

/**
 * Where connecting used to start. Links already sent — "finish the setup",
 * Google's return from a direct connection, a payout account's "connect a
 * bank" — land on the email flow now, at the same mailbox.
 */
export default async function LegacyConnectPage({
	searchParams,
}: {
	searchParams: Promise<Params>
}) {
	const params = await searchParams
	const source = params.source
		? await getNotificationSource(params.source).catch(() => null)
		: null
	const mailbox = source?.connectedMailboxId ?? params.mailbox

	const query = new URLSearchParams()
	if (mailbox) {
		query.set("mailbox", mailbox)
	}
	if (params.account) {
		query.set("account", params.account)
	}
	redirect(
		query.size > 0 ? `/inbox/connect?${query}` : "/inbox/connect",
	)
}
