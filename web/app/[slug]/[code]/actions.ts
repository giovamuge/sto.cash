"use server"

import { notFound, redirect } from "next/navigation"
import { z } from "zod"

import { requestCodePayment } from "@/lib/api/public-code"
import { text } from "@/lib/form"
import { isSlug } from "@/lib/link/slug"

export type CodeRequestState = {
	error?: "invalid" | "closed" | "busy" | "unavailable"
}

const schema = z.object({
	reference: z.string().max(100).optional(),
	name: z.string().max(120).optional(),
	email: z.string().email().max(254).optional(),
	quantity: z.coerce.number().int().min(1).max(99),
})

/**
 * Asks for a payment of the code and goes to its payer page. Only labels are
 * sent: what is owed is the code's, so nothing typed here changes it.
 */
export async function requestPaymentAction(
	slug: string,
	code: string,
	_previous: CodeRequestState,
	formData: FormData,
): Promise<CodeRequestState> {
	if (!isSlug(slug)) {
		notFound()
	}

	const parsed = schema.safeParse({
		reference: text(formData.get("reference")),
		name: text(formData.get("name")),
		email: text(formData.get("email")),
		quantity: formData.get("quantity") ?? 1,
	})
	if (!parsed.success) {
		return { error: "invalid" }
	}

	const result = await requestCodePayment(slug, code, {
		reference: parsed.data.reference ?? null,
		name: parsed.data.name ?? null,
		email: parsed.data.email ?? null,
		quantity: parsed.data.quantity,
	})

	switch (result.kind) {
		case "ok":
			redirect(`/pay/${encodeURIComponent(result.token)}`)
		case "notFound":
			notFound()
		case "invalid":
		case "closed":
		case "busy":
		case "unavailable":
			return { error: result.kind }
	}
}
