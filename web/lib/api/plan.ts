import "server-only"

import { apiFetch } from "@/lib/api/client"

/** The caller's Cloud plan; `plan` is null on a self-hosted deployment. */
export type OwnerPlan = {
	plan: "free" | "pro" | null
	proUntil: string | null
	/** Each null where there is no limit. */
	limits: {
		mailboxes: number | null
		paymentsPerMonth: number | null
		bankFeed: boolean
	}
	usage: { mailboxes: number; paymentsThisMonth: number }
	/** Where to pay for Pro, when the operator offers it. */
	upgradeUrl: string | null
}

export const getPlan = () => apiFetch<OwnerPlan>("/me/plan")
