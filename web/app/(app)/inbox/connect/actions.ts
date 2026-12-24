"use server"

import { redirect } from "next/navigation"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import {
	connectMailbox,
	sendMailboxProbe,
	setProbeKeywords,
} from "@/lib/api/connected-mailboxes"
import { text, type FormState } from "@/lib/form"
import { connectUrl } from "@/lib/mailboxes/connect-url"
import { revalidateViews } from "@/lib/revalidate"
import {
	FORWARDING_KINDS,
	filterFormatOf,
	type ForwardingKind,
} from "@/lib/mailboxes/forwarding-kind"
import {
	checkPhrases,
	readPhrases,
} from "@/lib/mailboxes/probe-keywords"

/*
 * Every step ends in a redirect carrying only ids (connectUrl). The connect
 * page works out the next step from the server's own records, so these
 * actions never have to know what comes after them.
 */

const mailboxSchema = z.object({
	address: z.string().trim().email(),
	kind: z.enum(
		FORWARDING_KINDS as [ForwardingKind, ...ForwardingKind[]],
	),
})

export async function connectMailboxAction(
	_previous: FormState,
	formData: FormData,
): Promise<FormState> {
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
					: error instanceof ApiError && error.isPlanLimit
						? "common.planLimit"
						: "common.genericError",
		}
	}

	revalidateViews("mailboxes")
	redirect(
		connectUrl({
			mailbox: mailbox.id,
			account: text(formData.get("account")),
		}),
	)
}

/**
 * "My filter is in place — send the test." The owner says how their filter
 * picks the mail: by words, which the test then carries, or by sender, in
 * which case it must also let the [StoCash-Verify] marker through. Every call
 * mints a fresh code, so this is also the retry; the time it went out is what
 * tells the page when to offer help.
 */
export async function sendProbeAction(
	_previous: FormState,
	formData: FormData,
): Promise<FormState> {
	const mailboxId = text(formData.get("mailbox"))
	if (!mailboxId) {
		return { error: "common.genericError" }
	}

	const byWords = formData.get("mode") === "keywords"
	const keywords = byWords
		? readPhrases(text(formData.get("keywords")))
		: []
	const problem = checkPhrases(keywords, { required: byWords })
	if (problem === "required") {
		return { error: "connect.filter.keywordsRequired" }
	}
	if (problem === "tooLong") {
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

	redirect(
		connectUrl({
			mailbox: mailboxId,
			confirmed: true,
			probe: String(Date.now()),
			account: text(formData.get("account")),
		}),
	)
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

	redirect(
		connectUrl({
			mailbox: mailboxId,
			confirmed: true,
			account: text(formData.get("account")),
			...(refusal
				? {
						failed: refusal,
						probe: text(formData.get("probe")),
					}
				: { probe: String(Date.now()) }),
		}),
	)
}
