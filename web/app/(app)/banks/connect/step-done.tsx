import { getTranslations } from "next-intl/server"

import { ButtonLink } from "@/components/ui/button"
import type { NotificationSource } from "@/lib/api/types"

/**
 * The end, and the two things worth doing next: ask someone for money now
 * that it will be noticed, or add another bank to the same mailbox — which
 * skips Google's verification, since the mailbox already passed it.
 */
export async function StepDone({
	source,
	mailboxId,
}: {
	source: NotificationSource
	mailboxId: string
}) {
	const t = await getTranslations("connect.done")

	return (
		<div className="flex flex-col items-center gap-4 p-6 text-center">
			<span className="anim-pop flex h-16 w-16 items-center justify-center rounded-full border-3 border-ink bg-moss text-2xl text-paper-50">
				✓
			</span>
			<p className="max-w-[46ch] text-sm font-bold">
				{t("message", { bank: source.displayName })}
			</p>
			<div className="flex flex-wrap justify-center gap-2">
				<ButtonLink href="/payments/new">
					{t("newRequest")} →
				</ButtonLink>
				<ButtonLink
					href={`/banks/connect?mailbox=${mailboxId}&confirmed=1`}
					variant="outline"
				>
					+ {t("anotherBank")}
				</ButtonLink>
			</div>
		</div>
	)
}
