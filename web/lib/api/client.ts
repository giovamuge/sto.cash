import "server-only"

import { cookies } from "next/headers"

import { callerHeaders } from "@/lib/api/caller"
import { apiUrl } from "@/lib/api/url"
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

/**
 * The API could not be reached at all — refused, unresolved, timed out.
 *
 * Distinct from ApiError on purpose: that one means the API answered and said
 * no, which is information about the request. This one says nothing about the
 * request and everything about the deployment, and the two must not be
 * confused — a connection refused is not an expired session, and treating it
 * as one would sign people out every time the API restarts.
 *
 * It exists mostly to carry a message worth reading. `fetch` reports this as a
 * bare "TypeError: fetch failed", which in a server log is indistinguishable
 * from every other cause and names neither the host nor the path.
 */
export class ApiUnavailableError extends Error {
	constructor(
		readonly url: string,
		cause: unknown,
	) {
		super(`StoCash API unreachable at ${url}`, { cause })
		this.name = "ApiUnavailableError"
	}
}

/** The code of the problem the API answers with when an action needs a verified address. */
export const EMAIL_NOT_VERIFIED = "email_not_verified"
export const PLAN_LIMIT = "plan_limit"

export class ApiError extends Error {
	constructor(
		readonly status: number,
		readonly detail: string | null,
		/**
		 * The problem's stable machine-readable `code` (snake_case, never
		 * reworded): branch on this, never on `detail`.
		 */
		readonly code: string | null = null,
	) {
		super(detail ?? `StoCash API returned ${status}`)
		this.name = "ApiError"
	}

	/** The account's plan does not include this: offer the upgrade. */
	get isPlanLimit() {
		return this.status === 403 && this.code === PLAN_LIMIT
	}

	/** Creating requests and accounts takes a verified address. */
	get isEmailNotVerified() {
		return this.status === 403 && this.code === EMAIL_NOT_VERIFIED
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
	/** A raw body with its own type — an image upload — instead of JSON. */
	binary?: { data: Uint8Array; type: string }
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
	return (await apiRequest<T>(path, options)).data
}

/** One page of a list, and where the next one starts (null on the last). */
export type Page<T> = { items: T[]; next: string | null }

/**
 * A list the API pages by keyset: the body is still the array, and the cursor
 * for the following page travels in `X-Next-Cursor`. A page is always asked
 * for with a limit — without one the API returns the whole list.
 */
export async function apiFetchPage<T>(
	path: string,
	options: RequestOptions = {},
): Promise<Page<T>> {
	const { data, headers } = await apiRequest<T[]>(path, options)
	return { items: data ?? [], next: headers.get("X-Next-Cursor") }
}

async function apiRequest<T>(
	path: string,
	options: RequestOptions,
): Promise<{ data: T; headers: Headers }> {
	const headers: Record<string, string> = await callerHeaders()

	if (options.binary !== undefined) {
		headers["Content-Type"] = options.binary.type
	} else if (options.body !== undefined) {
		headers["Content-Type"] = "application/json"
	}

	if (!options.anonymous) {
		const token = await bearer()
		if (token) {
			headers.Authorization = `Bearer ${token}`
		}
	}

	const url = apiUrl(path)

	let response: Response
	try {
		response = await fetch(url, {
			method: options.method ?? "GET",
			headers,
			body:
				options.binary !== undefined
					? new Uint8Array(options.binary.data)
					: options.body === undefined
						? undefined
						: JSON.stringify(options.body),
			cache: options.cache ?? "no-store",
		})
	} catch (cause) {
		throw new ApiUnavailableError(url, cause)
	}

	if (!response.ok) {
		const { detail, code } = await readError(response)
		throw new ApiError(response.status, detail, code)
	}

	// 204 and empty bodies are normal for sign-out and revoke.
	if (response.status === 204) {
		return { data: undefined as T, headers: response.headers }
	}

	const text = await response.text()
	if (text.length === 0) {
		return { data: undefined as T, headers: response.headers }
	}

	// A mail filter comes back as XML or plain text, not JSON. Parsing it
	// anyway threw, and every caller swallowed that into "no filter".
	const type = response.headers.get("content-type") ?? ""
	return {
		data: (type.includes("json") ? JSON.parse(text) : text) as T,
		headers: response.headers,
	}
}

/**
 * A binary resource — an image — or null when there is none or it cannot be
 * read. Kept apart from apiFetch, which decodes bodies as text.
 */
export async function apiFetchBytes(
	path: string,
): Promise<{ data: Uint8Array; type: string } | null> {
	const token = await bearer()
	try {
		const response = await fetch(apiUrl(path), {
			headers: {
				...(await callerHeaders()),
				...(token
					? { Authorization: `Bearer ${token}` }
					: {}),
			},
			cache: "no-store",
		})
		if (!response.ok) {
			return null
		}
		return {
			data: new Uint8Array(await response.arrayBuffer()),
			type: response.headers.get("content-type") ?? "",
		}
	} catch {
		return null
	}
}

/**
 * The API reports every refusal as a problem document (RFC 9457,
 * `application/problem+json`): `detail` is human text, `code` the stable
 * machine-readable reason. Anything else — an HTML error page from a proxy,
 * an empty body — must not crash the parse, so it degrades to nulls and the
 * caller shows a generic message.
 */
async function readError(
	response: Response,
): Promise<{ detail: string | null; code: string | null }> {
	try {
		const payload = await response.json()
		return {
			detail:
				typeof payload?.detail === "string"
					? payload.detail
					: typeof payload?.title === "string"
						? payload.title
						: null,
			code:
				typeof payload?.code === "string"
					? payload.code
					: null,
		}
	} catch {
		return { detail: null, code: null }
	}
}
