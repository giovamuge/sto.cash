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

/**
 * The API reports every refusal as a problem document (RFC 9457,
 * `application/problem+json`): `detail` is human text, `code` the stable
 * machine-readable reason. Anything else — an HTML error page from a proxy,
 * an empty body — must not crash the parse, so it degrades to nulls and the
 * caller shows a generic message.
 */
export async function readError(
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
