/**
 * The connect flow's address, built in one place. Every step carries only ids
 * (and the moment a test went out); the page works out the step from the
 * server's own records.
 */
export type ConnectParams = {
	mailbox?: string
	account?: string
	confirmed?: boolean
	probe?: string
	failed?: string
}

export function connectUrl(params: ConnectParams = {}): string {
	const query = new URLSearchParams()
	if (params.mailbox) {
		query.set("mailbox", params.mailbox)
	}
	if (params.confirmed) {
		query.set("confirmed", "1")
	}
	if (params.probe) {
		query.set("probe", params.probe)
	}
	if (params.failed) {
		query.set("failed", params.failed)
	}
	if (params.account) {
		query.set("account", params.account)
	}

	const search = query.toString()
	return search ? `/inbox/connect?${search}` : "/inbox/connect"
}
