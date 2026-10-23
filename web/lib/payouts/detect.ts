import {
	isValidIban,
	looksLikeIban,
	normalizeIban,
} from "@/lib/banks/from-iban"
import type { PayoutMethodKind } from "@/lib/payouts/method"

/**
 * What someone pasted, read as a way to be paid.
 *
 * The fastest form is the one that asks nothing: people already have their
 * IBAN or their paypal.me link on the clipboard, so one field accepts either
 * and picks the method for them. Recognition is by host for links and by
 * shape for IBANs; anything else is left undecided rather than guessed, and
 * the user chooses the method by hand.
 */
export type DetectedMethod = {
	kind: PayoutMethodKind
	/** The IBAN normalized, or the handle alone. */
	value: string
	/** For an IBAN: whether its check digits are right. Always true otherwise. */
	valid: boolean
}

const HOSTS: readonly { pattern: RegExp; kind: PayoutMethodKind }[] =
	[
		{ pattern: /(^|\.)paypal\.(me|com)$/, kind: "paypal" },
		{ pattern: /(^|\.)revolut\.(me|com)$/, kind: "revolut" },
		{ pattern: /(^|\.)satispay\.com$/, kind: "satispay" },
	]

export function detectPayoutMethod(
	input: string,
): DetectedMethod | null {
	const text = input.trim()
	if (text.length === 0) {
		return null
	}

	if (looksLikeIban(text)) {
		const iban = normalizeIban(text)
		return { kind: "iban", value: iban, valid: isValidIban(iban) }
	}

	const url = parseUrl(text)
	if (!url) {
		return null
	}

	const host = url.hostname.toLowerCase()
	const match = HOSTS.find((entry) => entry.pattern.test(host))
	if (!match) {
		return null
	}

	const handle = handleFromPath(url.pathname)
	return handle
		? { kind: match.kind, value: handle, valid: true }
		: null
}

/** Accepts a link with or without its scheme — "paypal.me/anna" included. */
function parseUrl(text: string): URL | null {
	if (/\s/.test(text) || !text.includes(".")) {
		return null
	}

	try {
		return new URL(
			/^https?:\/\//i.test(text) ? text : `https://${text}`,
		)
	} catch {
		return null
	}
}

/**
 * The profile segment of the path. Satispay nests it under `/app/pay/`, and
 * a paypal.me link may carry an amount after it (`/anna/10EUR`) — the first
 * segment that is not a known prefix is the handle either way.
 */
function handleFromPath(path: string): string | null {
	const segments = path
		.split("/")
		.map((segment) =>
			decodeURIComponent(segment).replace(/^@/, ""),
		)
		.filter((segment) => segment.length > 0)

	const skip = new Set(["app", "pay", "paypalme"])
	return (
		segments.find(
			(segment) => !skip.has(segment.toLowerCase()),
		) ?? null
	)
}

/**
 * Normalizes what the user typed in a handle-only field — a bare name, an
 * @name, or the link — to the handle, matching what the API stores.
 */
export function handleFromInput(input: string): string {
	const detected = detectPayoutMethod(input)
	if (detected && detected.kind !== "iban") {
		return detected.value
	}

	return input.trim().replace(/^@/, "")
}
