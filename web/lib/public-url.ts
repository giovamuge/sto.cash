import "server-only"

/**
 * An absolute URL on this service's public origin — what goes into a link the
 * owner sends someone. Read from PUBLIC_URL rather than from the request, so
 * a link built behind a proxy never carries an internal host name.
 */
export function publicUrl(path: string): string {
	const origin = (
		process.env.PUBLIC_URL ?? "http://localhost:3000"
	).replace(/\/+$/, "")
	return `${origin}${path.startsWith("/") ? path : `/${path}`}`
}
