import { getTranslations } from "next-intl/server"

import { sendProbeAction } from "@/app/(app)/banks/connect/actions"
import { AutoRefresh } from "@/components/auto-refresh"
import { Button, ButtonLink } from "@/components/ui/button"
import type { NotificationSource } from "@/lib/api/types"

/**
 * Waiting for the probe to come back through the filter. This proves the
 * whole path — filter, forwarding, delivery — with a message we sent, instead
 * of waiting days for the first real transfer to find out it was broken.
 */
export async function StepVerify({
	source,
}: {
	source: NotificationSource
}) {
	const t = await getTranslations("connect.verify")

	return (
		<div className="flex flex-col items-center gap-4 p-6 text-center">
			<span className="anim-blink text-3xl text-moss">●</span>
			<p className="max-w-[46ch] text-sm font-bold">
				{t("waiting")}
			</p>
			<p className="max-w-[46ch] text-[11px] text-ink-700">
				{t("hint")}
			</p>
			<AutoRefresh />
			<div className="flex flex-wrap justify-center gap-2">
				<ButtonLink
					href={`/banks/connect?source=${source.id}`}
					variant="ghost"
					size="sm"
				>
					← {t("backToFilter")}
				</ButtonLink>
				<form action={sendProbeAction}>
					<input
						type="hidden"
						name="source"
						value={source.id}
					/>
					<Button type="submit" variant="outline" size="sm">
						{t("resend")}
					</Button>
				</form>
			</div>
		</div>
	)
}
