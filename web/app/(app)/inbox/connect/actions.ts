"use server"

import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import {
	connectMailbox,
	sendMailboxProbe,
	setProbeKeywords,
} from "@/lib/api/connected-mailboxes"
import {
	FORWARDING_KINDS,
	filterFormatOf,
	type ForwardingKind,
} from "@/lib/mailboxes/forwarding-kind"

/**
 * Every step ends in a redirect carrying only ids. The connect page then works
 * out the next step from the server's own records, so these actions never
 * have to know what comes after them.
 */
export type ConnectState = { error?: string }

function text(value: FormDataEntryValue | null) {
	const trimmed = typeof value === "string" ? value.trim() : ""
	return trimmed.length > 0 ? trimmed : undefined
}

function connectUrl(mailboxId: string, account?: string) {
	const query = new URLSearchParams({ mailbox: mailboxId })
	if (account) {
		query.set("account", account)
	}
	return `/inbox/connect?${query}`
}

const mailboxSchema = z.object({
	address: z.string().trim().email(),
	kind: z.enum(
		FORWARDING_KINDS as [ForwardingKind, ...ForwardingKind[]],
	),
})

export async function connectMailboxAction(
	_previous: ConnectState,
	formData: FormData,
): Promise<ConnectState> {
	const parsed = mailboxSchema.safeParse({
		address: formData.get("address"),
		kind: formData.get("kind") ?? "Other",
	})
	if (!parsed.success) {
		return { error: "connect.email.invalid" }
	}

	let mailbox
	try {
		// Idempotent per address: typing an email already connected returns
		// the mailbox, and the confirmed forwarding address, it already has.
		mailbox = await connectMailbox({
			address: parsed.data.address,
			provider: filterFormatOf(parsed.data.kind),
		})
	} catch (error) {
		// 501: a Cloud deployment with no ingest domain or key cannot issue
		// the address forwarding needs — the operator's to fix, not the user's.
		return {
			error:
				error instanceof ApiError && error.status === 501
					? "connect.email.unavailable"
					: "common.genericError",
		}
	}

	revalidatePath("/inbox")
	redirect(connectUrl(mailbox.id, text(formData.get("account"))))
}

const KEYWORD_LIMIT = { count: 5, length: 60 } as const

/** One phrase per line; blank lines dropped. */
function phrases(value: FormDataEntryValue | null) {
	return typeof value === "string"
		? value
				.split(/\r?\n/)
				.map((line) => line.trim())
				.filter((line) => line.length > 0)
		: []
}

/**
 * "My filter is in place — send the test." The owner says how their filter
 * picks the mail: by words, which the test then carries, or by sender, in
 * which case it must also let the [StoCash-Verify] marker through. Every call
 * mints a fresh code, so this is also the retry; the time it went out is what
 * tells the page when to offer help.
 */
export async function sendProbeAction(
	_previous: ConnectState,
	formData: FormData,
): Promise<ConnectState> {
	const mailboxId = text(formData.get("mailbox"))
	if (!mailboxId) {
		return { error: "common.genericError" }
	}

	const keywords =
		formData.get("mode") === "keywords"
			? phrases(formData.get("keywords"))
			: []
	if (
		formData.get("mode") === "keywords" &&
		keywords.length === 0
	) {
		return { error: "connect.filter.keywordsRequired" }
	}
	if (
		keywords.length > KEYWORD_LIMIT.count ||
		keywords.some(
			(keyword) => keyword.length > KEYWORD_LIMIT.length,
		)
	) {
		return { error: "connect.filter.keywordsTooLong" }
	}

	try {
		await setProbeKeywords(mailboxId, keywords)
		await sendMailboxProbe(mailboxId)
	} catch (error) {
		return {
			error:
				error instanceof ApiError && error.status === 429
					? "connect.filter.tooMany"
					: "common.genericError",
		}
	}

	const query = new URLSearchParams({
		mailbox: mailboxId,
		confirmed: "1",
		probe: String(Date.now()),
	})
	const account = text(formData.get("account"))
	if (account) {
		query.set("account", account)
	}
	redirect(`/inbox/connect?${query}`)
}

/**
 * Sends the test again with the words already declared — from the waiting
 * step, or from the email's own page.
 */
export async function resendProbeAction(formData: FormData) {
	const mailboxId = text(formData.get("mailbox"))
	if (!mailboxId) {
		return
	}

	// A refused send (too many in a row, or an outage) is said as such: the
	// page used to start waiting for a test that never went out.
	const refusal = await sendMailboxProbe(mailboxId).then(
		() => null,
		(error: unknown) =>
			error instanceof ApiError && error.status === 429
				? "tooMany"
				: "failed",
	)

	const query = new URLSearchParams({
		mailbox: mailboxId,
		confirmed: "1",
	})
	const previous = text(formData.get("probe"))
	if (refusal) {
		query.set("failed", refusal)
		if (previous) {
			query.set("probe", previous)
		}
	} else {
		query.set("probe", String(Date.now()))
	}
	const account = text(formData.get("account"))
	if (account) {
		query.set("account", account)
	}
	redirect(`/inbox/connect?${query}`)
}
