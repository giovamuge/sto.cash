"use server"

import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import {
	connectMailbox,
	getConnectedMailbox,
} from "@/lib/api/connected-mailboxes"
import { getIngestionStatus } from "@/lib/api/ingestion"
import * as sources from "@/lib/api/notification-sources"
import { findBank } from "@/lib/banks/catalog"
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
	return `/email/connect?${query}`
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

	revalidatePath("/email")
	redirect(connectUrl(mailbox.id, text(formData.get("account"))))
}

/**
 * Links the chosen banks to the mailbox. Only catalog entries: what each bank
 * sends from is read here, never from the form, so no hand-typed rule can
 * forward the wrong mail.
 *
 * On a mailbox not yet proven, the flow carries on to forwarding and the one
 * filter for all of them. On a proven one there is nothing left to prove —
 * the owner only imports the new bank's own filter.
 */
export async function addBanksAction(
	_previous: ConnectState,
	formData: FormData,
): Promise<ConnectState> {
	const mailboxId = text(formData.get("mailbox"))
	const banks = formData
		.getAll("bank")
		.map((id) =>
			typeof id === "string" ? findBank(id) : undefined,
		)
		.filter((bank) => bank !== undefined)
	if (!mailboxId || banks.length === 0) {
		return { error: "connect.banks.none" }
	}

	const account = text(formData.get("account"))
	let mailbox
	const created = []
	try {
		const status = await getIngestionStatus()
		mailbox = await getConnectedMailbox(mailboxId)
		const filterFormat =
			status.deploymentMode === "SelfHosted"
				? "Manual"
				: mailbox.provider
		for (const bank of banks) {
			created.push(
				await sources.createNotificationSource({
					connectedMailboxId: mailbox.id,
					displayName: bank.name,
					senderPattern: bank.senderPattern,
					filterFormat,
					contentKeywords: bank.contentKeywords,
					amountLabel: bank.amountLabel,
					ibanLabel: bank.ibanLabel,
					debtorLabel: bank.debtorLabel,
					payoutAccountId: account,
				}),
			)
		}
	} catch {
		return { error: "common.genericError" }
	}

	revalidatePath("/banks")
	revalidatePath("/email")
	revalidatePath("/payout-methods")

	if (mailbox.state !== "Connected") {
		redirect(connectUrl(mailbox.id, account))
	}
	const [only] = created
	redirect(
		created.length === 1 && only
			? `/banks/${only.id}?added=1`
			: `/email/${mailbox.id}`,
	)
}

/**
 * "I have imported the filter." Sends the probe that should come back through
 * it. Any bank of the mailbox carries it — the rule is one, and the probe
 * coming back connects them all. Every call mints a fresh code, so this is
 * also the retry; the time it went out is what tells the page when to offer
 * help.
 */
export async function sendProbeAction(formData: FormData) {
	const mailboxId = text(formData.get("mailbox"))
	if (!mailboxId) {
		return
	}

	const own = (
		await sources.listNotificationSources().catch(() => [])
	).filter((source) => source.connectedMailboxId === mailboxId)
	const carrier =
		own.find((source) => source.state === "Pending") ?? own[0]
	if (carrier) {
		await sources
			.sendSourceProbe(carrier.id)
			.catch(() => undefined)
	}

	const query = new URLSearchParams({
		mailbox: mailboxId,
		confirmed: "1",
		probe: String(Date.now()),
	})
	redirect(`/email/connect?${query}`)
}
