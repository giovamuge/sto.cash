import "server-only"

import { cache } from "react"

import { apiFetch } from "@/lib/api/client"
import { path } from "@/lib/api/url"
import type { Payment } from "@/lib/api/types"

export type Frequency = "Weekly" | "Monthly" | "Yearly"

export type Schedule = {
	id: string
	amount: number
	currency: string
	description: string | null
	payerName: string | null
	payerEmail: string | null
	payoutAccountId: string | null
	frequency: Frequency
	interval: number
	firstDueDate: string
	occurrences: number | null
	generatedCount: number
	nextDueDate: string | null
	status: "Active" | "Paused" | "Ended"
	createdAt: string
}

export type CreateScheduleInput = {
	amount: number
	currency: string
	frequency: Frequency
	firstDueDate: string
	interval?: number
	occurrences?: number | null
	description?: string | null
	payerName?: string | null
	payerEmail?: string | null
	payoutAccountId?: string | null
	expectedPayerIban?: string | null
}

export const listSchedules = cache(() =>
	apiFetch<Schedule[]>("/schedules"),
)

export function getSchedule(id: string) {
	return apiFetch<Schedule>(path`/schedules/${id}`)
}

export function listScheduleOccurrences(id: string) {
	return apiFetch<Payment[]>(path`/schedules/${id}/payments`)
}

export function createSchedule(input: CreateScheduleInput) {
	return apiFetch<Schedule>("/schedules", {
		method: "POST",
		body: input,
	})
}

export function changeSchedule(
	id: string,
	change: "pause" | "resume" | "end",
) {
	return apiFetch<void>(path`/schedules/${id}/${change}`, {
		method: "POST",
	})
}
