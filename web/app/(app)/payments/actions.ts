"use server"

import {
	backWithFailure,
	succeeded,
} from "@/app/(app)/action-failure"
import { revalidatePath } from "next/cache"
import { redirect } from "next/navigation"
import { z } from "zod"

import { ApiError } from "@/lib/api/client"
import * as payments from "@/lib/api/payments"
import * as schedules from "@/lib/api/schedules"
import { parseAmount } from "@/lib/money"

/**
 * Error keys are absolute paths into the message catalogue, so FormError can
 * resolve any of them without the form knowing which namespace a given failure
 * came from.
 *
 * Success is not a state: creating a request redirects to the payment's own
 * page, where the link to send is shown and still there after a refresh.
 */
export type ActionState = {
	error?: string
}

const createSchema = z.object({
	amount: z.number().positive(),
	currency: z.string().trim().length(3),
	expectedPayerIban: z.string().trim().min(1).optional(),
	payoutAccountId: z.string().trim().min(1).optional(),
	payerName: z.string().trim().min(1).max(120).optional(),
	description: z.string().trim().min(1).max(140).optional(),
	dueDate: z
		.string()
		.regex(/^\d{4}-\d{2}-\d{2}$/)
		.optional(),
	payerEmail: z.string().trim().email().optional(),
	reminders: z.boolean(),
	repeat: z.enum(["once", "Weekly", "Monthly", "Yearly"]),
	occurrences: z.number().int().min(1).max(520).optional(),
})

function optional(value: FormDataEntryValue | null) {
	const text = typeof value === "string" ? value.trim() : ""
	return text.length > 0 ? text : undefined
}

function errorFor(issues: z.ZodIssue[]): string {
	const field = issues[0]?.path[0]
	switch (field) {
		case "amount":
			return "payments.amountPositive"
		case "payerEmail":
			return "request.errors.email"
		case "dueDate":
			return "request.errors.dueDate"
		default:
			return "common.genericError"
	}
}

/**
 * One form, two outcomes. A one-off request becomes a payment and lands on
 * its page with the link to send; a repeating one becomes a schedule, whose
 * first instalment the API issues at once when it is close enough, and lands
 * on the schedule's page.
 */
export async function createPaymentAction(
	_previous: ActionState,
	formData: FormData,
): Promise<ActionState> {
	const occurrences = optional(formData.get("occurrences"))
	const parsed = createSchema.safeParse({
		// Parsed here rather than coerced by zod: `Number("42,50")` is NaN,
		// which would reject an amount the user wrote correctly for their
		// locale. Null falls through to the same "amountPositive" error.
		amount: parseAmount(String(formData.get("amount") ?? "")),
		currency: formData.get("currency"),
		expectedPayerIban: optional(
			formData.get("expectedPayerIban"),
		),
		payoutAccountId: optional(formData.get("payoutAccountId")),
		payerName: optional(formData.get("payerName")),
		description: optional(formData.get("description")),
		dueDate: optional(formData.get("dueDate")),
		payerEmail: optional(formData.get("payerEmail")),
		reminders: formData.get("reminders") === "on",
		repeat: formData.get("repeat") ?? "once",
		occurrences: occurrences ? Number(occurrences) : undefined,
	})

	if (!parsed.success) {
		return { error: errorFor(parsed.error.issues) }
	}

	const {
		repeat,
		occurrences: count,
		reminders,
		dueDate,
		...request
	} = parsed.data

	if (repeat !== "once") {
		if (!dueDate) {
			return { error: "request.errors.firstDate" }
		}

		let schedule
		try {
			schedule = await schedules.createSchedule({
				...request,
				// Without reminders the address has no use, so it is not kept.
				payerEmail: reminders ? request.payerEmail : null,
				frequency: repeat,
				firstDueDate: dueDate,
				occurrences: count ?? null,
			})
		} catch (error) {
			return { error: creationError(error) }
		}

		revalidatePath("/payments", "layout")
		redirect(`/payments/recurring/${schedule.id}?created=1`)
	}

	let created
	try {
		created = await payments.createPayment({
			...request,
			dueDate,
			reminders,
		})
	} catch (error) {
		return { error: creationError(error) }
	}

	revalidatePath("/payments")
	redirect(`/payments/${created.id}?created=1`)
}

export async function markPaidAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(payments.markPaid(id)))) {
		backWithFailure(`/payments/${id}`)
	}
	revalidatePath("/payments", "layout")
}

export async function changeScheduleAction(formData: FormData) {
	const id = formData.get("id")
	const change = formData.get("change")
	if (
		typeof id !== "string" ||
		(change !== "pause" &&
			change !== "resume" &&
			change !== "end")
	) {
		return
	}

	if (!(await succeeded(schedules.changeSchedule(id, change)))) {
		backWithFailure(`/payments/recurring/${id}`)
	}
	revalidatePath("/payments", "layout")
}

export async function confirmPaidAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payments.confirmPaid(id)
	revalidatePath(`/payments/${id}`)
	revalidatePath("/payments")
	revalidatePath("/review")
}

export async function dismissReviewAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	await payments.dismissReview(id)
	revalidatePath(`/payments/${id}`)
	revalidatePath("/payments")
	revalidatePath("/review")
}

/** Why a request could not be created, as a message key. */
function creationError(error: unknown) {
	return error instanceof ApiError && error.isEmailNotVerified
		? "common.verifyEmailRequired"
		: "common.genericError"
}
