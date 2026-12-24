"use server"

import {
	backWithFailure,
	succeeded,
} from "@/app/(app)/action-failure"

import * as payments from "@/lib/api/payments"
import * as schedules from "@/lib/api/schedules"
import { type FormState } from "@/lib/form"
import { revalidateViews } from "@/lib/revalidate"

export async function markPaidAction(formData: FormData) {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(payments.markPaid(id)))) {
		backWithFailure(`/payments/${id}`)
	}
	revalidateViews("payments")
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
	revalidateViews("payments")
}

export async function confirmPaidAction(
	formData: FormData,
): Promise<FormState | void> {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(payments.confirmPaid(id)))) {
		return { error: "common.genericError" }
	}
	revalidateViews("payments")
}

export async function dismissReviewAction(
	formData: FormData,
): Promise<FormState | void> {
	const id = formData.get("id")
	if (typeof id !== "string") {
		return
	}

	if (!(await succeeded(payments.dismissReview(id)))) {
		return { error: "common.genericError" }
	}
	revalidateViews("payments")
}
