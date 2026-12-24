import { getTranslations } from "next-intl/server"

import { StatusLabel, type StatusTone } from "@/components/ui/badge"
import type { CodeAvailability } from "@/lib/api/payment-codes"

const TONE: Record<CodeAvailability, StatusTone> = {
	Available: "paid",
	Inactive: "closed",
	Expired: "closed",
	SoldOut: "pending",
}

/** Whether the code's link takes payments right now, and if not, why. */
export async function CodeStatus({
	availability,
}: {
	availability: CodeAvailability
}) {
	const t = await getTranslations("codes.availability")
	return (
		<StatusLabel tone={TONE[availability]}>
			{t(availability)}
		</StatusLabel>
	)
}
