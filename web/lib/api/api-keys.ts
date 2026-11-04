import "server-only"

import { apiFetch, path } from "@/lib/api/client"
import type { ApiKey, IssuedApiKey } from "@/lib/api/types"

export function listApiKeys() {
	return apiFetch<ApiKey[]>("/api-keys")
}

/**
 * The response carries the secret, and nothing ever will again — the API
 * stores only its digest. Whatever calls this is responsible for showing it
 * once and never persisting it.
 */
export function createApiKey(input: {
	name: string
	scopes?: string[] | null
	expiresAt?: string | null
}) {
	return apiFetch<IssuedApiKey>("/api-keys", {
		method: "POST",
		body: input,
	})
}

export function revokeApiKey(id: string) {
	return apiFetch<void>(path`/api-keys/${id}/revoke`, {
		method: "POST",
	})
}
