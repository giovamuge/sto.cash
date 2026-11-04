"use server"

import {
	backWithFailure,
	succeeded,
} from "@/app/(app)/action-failure"
import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"

import {
	deleteMailbox,
	disconnectDirect,
} from "@/lib/api/connected-mailboxes"
import { deleteNotificationSource } from "@/lib/api/notification-sources"

/**
 * Takes a forwarding email off the account, with its banks and inbox. The
 * owner's own forwarding and filter are theirs to delete; the confirmation
 * already said so.
 */
export async function removeMailboxAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(deleteMailbox(id)))) {
		backWithFailure(`/inbox/${id}`)
	}
	revalidatePath("/payout-methods")
	redirect("/inbox")
}

/** Revokes a direct connection's grant at Google and deletes it. */
export async function disconnectDirectAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(disconnectDirect(id)))) {
		backWithFailure(`/inbox/${id}`)
	}
	revalidatePath("/inbox")
	revalidatePath(`/inbox/${id}`)
	revalidatePath("/payout-methods")
}

/**
 * Takes off a sender no account points at — one left from before senders
 * belonged to accounts. The owner's own filter keeps forwarding its mail,
 * which then matches nothing.
 */
export async function removeSenderAction(formData: FormData) {
	const id = formData.get("id")
	const mailbox = formData.get("mailbox")
	if (typeof id !== "string" || typeof mailbox !== "string") {
		return
	}

	if (!(await succeeded(deleteNotificationSource(id)))) {
		backWithFailure(`/inbox/${mailbox}`)
	}
	revalidatePath(`/inbox/${mailbox}`)
}
