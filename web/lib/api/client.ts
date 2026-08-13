import "server-only"

import { cookies } from "next/headers"

import { SESSION_COOKIE } from "@/lib/session"

/**
 * The only place this app talks to the StoCash API.
 *
 * It is server-only, deliberately. The session token lives in an httpOnly
 * cookie the browser cannot read, so every call is made by the Next server on
 * the user's behalf. Two things follow from that:
 *
 * - a cross-site scripting bug cannot exfiltrate the credential, because no
 *   script ever holds it;
 * - the API needs no CORS configuration at all, because no browser ever
 *   contacts it directly.
 *
 * The cost is that a component wanting API data must be a Server Component or
 * go through a Server Action. That is the intended shape anyway: it keeps the
 * client bundle small, which is what matters on a small VPS.
 */

const BASE_URL =
	process.env.STOCASH_API_URL ?? "http://localhost:5145"

export class ApiError extends Error {
	constructor(
		readonly status: number,
		readonly detail: string | null,
	) {
		super(detail ?? `StoCash API returned ${status}`)
		this.name = "ApiError"
	}

	get isUnauthorized() {
		return this.status === 401
	}

	get isConflict() {
		return this.status === 409
	}

	get isNotFound() {
		return this.status === 404
	}
}

type RequestOptions = {
	method?: "GET" | "POST" | "PUT" | "DELETE"
	body?: unknown
	/** Omit the bearer token — sign-up, sign-in and email verification. */
	anonymous?: boolean
	/**
	 * Next's fetch cache. Anything reflecting account state is read fresh:
	 * showing a stale payment status would be worse than a slower page.
	 */
	cache?: RequestCache
}

async function bearer(): Promise<string | null> {
	const store = await cookies()
	return store.get(SESSION_COOKIE)?.value ?? null
}

export async function apiFetch<T>(
	path: string,
	options: RequestOptions = {},
): Promise<T> {
	const headers: Record<string, string> = {}

	if (options.body !== undefined) {
		headers["Content-Type"] = "application/json"
	}

	if (!options.anonymous) {
		const token = await bearer()
		if (token) {
			headers.Authorization = `Bearer ${token}`
		}
	}

	const response = await fetch(`${BASE_URL}${path}`, {
		method: options.method ?? "GET",
		headers,
		body:
			options.body === undefined
				? undefined
				: JSON.stringify(options.body),
		cache: options.cache ?? "no-store",
	})

	if (!response.ok) {
		throw new ApiError(response.status, await readError(response))
	}

	// 204 and empty bodies are normal for sign-out and revoke.
	if (response.status === 204) {
		return undefined as T
	}

	const text = await response.text()
	return (text.length > 0 ? JSON.parse(text) : undefined) as T
}

/**
 * The API reports expected failures as `{ "error": "..." }`. Anything else —
 * an HTML error page from a proxy, an empty body — must not crash the parse,
 * so it degrades to null and the caller shows a generic message.
 */
async function readError(response: Response): Promise<string | null> {
	try {
		const payload = await response.json()
		return typeof payload?.error === "string"
			? payload.error
			: null
	} catch {
		return null
	}
}
