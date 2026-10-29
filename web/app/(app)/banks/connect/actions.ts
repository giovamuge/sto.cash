"use server"

import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import {
	authorizeGmail,
	connectMailbox,
} from "@/lib/api/connected-mailboxes"
import * as sources from "@/lib/api/notification-sources"

/**
 * Every step ends in a redirect to the connect page carrying only ids. The
 * page then works out the next step from the server's own records, so these
 * actions never have to know what comes after them.
 */
export type ConnectState = { error?: string }

function text(value: FormDataEntryValue | null) {
	const trimmed = typeof value === "string" ? value.trim() : ""
	return trimmed.length > 0 ? trimmed : undefined
}

function withAccount(query: URLSearchParams, formData: FormData) {
	const account = text(formData.get("account"))
	if (account) {
		query.set("account", account)
	}
	return `/banks/connect?${query}`
}

const mailboxSchema = z.object({
	address: z.string().trim().email(),
	provider: z.enum(["Gmail", "Sieve", "Manual"]),
})

export async function connectMailboxAction(
	_previous: ConnectState,
	formData: FormData,
): Promise<ConnectState> {
	const parsed = mailboxSchema.safeParse({
		address: formData.get("address"),
		provider: formData.get("provider") ?? "Manual",
	})
	if (!parsed.success) {
		return { error: "connect.email.invalid" }
	}

	let mailbox
	try {
		// Idempotent per address: a second bank from the same inbox gets the
		// mailbox, and the verified forwarding address, it already has.
		mailbox = await connectMailbox(parsed.data)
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

	redirect(
		withAccount(
			new URLSearchParams({ mailbox: mailbox.id }),
			formData,
		),
	)
}

/**
 * Sends the owner to Google to grant read-only access to their Gmail. Google
 * brings them back to `/mailboxes/google/callback`, which lands them on this
 * page with the new mailbox, so the flow carries on at choosing the bank.
 */
export async function connectGmailAction(
	_previous: ConnectState,
	formData: FormData,
): Promise<ConnectState> {
	const account = text(formData.get("account"))
	const returnUrl = account
		? `/banks/connect?account=${encodeURIComponent(account)}`
		: "/banks/connect"

	let url
	try {
		;({ url } = await authorizeGmail({
			returnUrl,
			loginHint: text(formData.get("address")),
		}))
	} catch (error) {
		return {
			error:
				error instanceof ApiError && error.status === 501
					? "connect.direct.errors.disabled"
					: "common.genericError",
		}
	}

	redirect(url)
}

const sourceSchema = z.object({
	connectedMailboxId: z.string().min(1),
	displayName: z.string().trim().min(1).max(200),
	senderPattern: z.string().trim().min(3).max(200),
	filterFormat: z.enum(["Gmail", "Sieve", "Manual"]),
	contentKeywords: z.array(z.string().trim().min(1)).optional(),
	amountLabel: z.string().trim().min(1).optional(),
	payoutAccountId: z.string().min(1).optional(),
})

/** Keywords are typed comma- or line-separated — whichever comes naturally. */
function keywords(value: FormDataEntryValue | null) {
	const list = (typeof value === "string" ? value : "")
		.split(/[\n,]/)
		.map((entry) => entry.trim())
		.filter((entry) => entry.length > 0)
	return list.length > 0 ? list : undefined
}

export async function createSourceAction(
	_previous: ConnectState,
	formData: FormData,
): Promise<ConnectState> {
	const parsed = sourceSchema.safeParse({
		connectedMailboxId: formData.get("mailbox"),
		displayName: formData.get("displayName"),
		senderPattern: formData.get("senderPattern"),
		filterFormat: formData.get("filterFormat"),
		contentKeywords: keywords(formData.get("contentKeywords")),
		amountLabel: text(formData.get("amountLabel")),
		payoutAccountId: text(formData.get("account")),
	})
	if (!parsed.success) {
		return { error: "connect.bank.invalid" }
	}

	let created
	try {
		created = await sources.createNotificationSource(parsed.data)
	} catch {
		return { error: "common.genericError" }
	}

	revalidatePath("/payout-methods")
	revalidatePath("/banks")
	redirect(`/banks/connect?source=${created.id}`)
}

/**
 * "I have imported the filter." Sends the probe that should come back through
 * it; every call mints a fresh code, so this is also the retry.
 */
export async function sendProbeAction(formData: FormData) {
	const id = text(formData.get("source"))
	if (!id) {
		return
	}

	await sources.sendSourceProbe(id).catch(() => undefined)
	redirect(`/banks/connect?source=${id}&probe=1`)
}
