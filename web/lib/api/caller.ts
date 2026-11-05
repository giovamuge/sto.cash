import "server-only"

import { headers } from "next/headers"

/**
 * Who the visitor is, for the API's rate limits. Every call the web server
 * makes reaches the API from the web server's own address, so without this
 * each limit would be one bucket shared by every visitor.
 *
 * Caddy sets X-Forwarded-For to the address it accepted the connection from
 * and drops whatever the client sent, so its last entry is the visitor. The
 * API believes the header only from addresses in Proxy:TrustedNetworks; in
 * development, with no proxy in front, there is nothing to forward.
 */
export async function callerHeaders(): Promise<
	Record<string, string>
> {
	const forwarded = (await headers()).get("x-forwarded-for")
	const visitor = forwarded?.split(",").at(-1)?.trim()
	return visitor ? { "X-Forwarded-For": visitor } : {}
}
