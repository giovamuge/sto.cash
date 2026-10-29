"use server"

import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"

import {
	deleteMailbox,
	disconnectDirect,
} from "@/lib/api/connected-mailboxes"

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

	await deleteMailbox(id).catch(() => undefined)
	revalidatePath("/banks")
	redirect("/email")
}

/** Revokes a direct connection's grant at Google and deletes it. */
export async function disconnectDirectAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await disconnectDirect(id).catch(() => undefined)
	revalidatePath("/email")
	revalidatePath(`/email/${id}`)
	revalidatePath("/banks")
}
