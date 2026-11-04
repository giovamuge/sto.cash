import Link from "next/link"
import { getFormatter, getTranslations } from "next-intl/server"

import { markPaidAction } from "@/app/(app)/payments/actions"
import { ConfirmSubmit } from "@/components/confirm-submit"
import { LoadFailed } from "@/components/ui/load-failed"
import { Section } from "@/components/ui/section"
import type { PaymentNotice } from "@/lib/api/payments"
import type { Payment } from "@/lib/api/types"

/**
 * Chasing this payment: when it falls due, which emails have gone out, and
 * the one thing only the owner can do — say it was paid in a way nothing
 * could see, like cash.
 */
export async function CollectionPanel({
	payment,
	notices: pending,
}: {
	payment: Payment
	/** Started with the page; null when it could not be read. */
	notices: Promise<PaymentNotice[] | null>
}) {
	const t = await getTranslations("collection")
	const format = await getFormatter()
	const notices = await pending
	const payable =
		payment.status === "Pending" ||
		payment.status === "NeedsReview"

	if (!payable && notices?.length === 0 && !payment.dueDate) {
		return null
	}

	return (
		<Section title={t("title").toUpperCase()}>
			<div className="flex flex-col gap-3 p-4 text-xs">
				{payment.dueDate ? (
					<p>
						<span className="micro-label mr-2">
							{t("dueDate")}
						</span>
						<strong>
							{format.dateTime(
								new Date(payment.dueDate),
								{ dateStyle: "long" },
							)}
						</strong>
					</p>
				) : null}

				{payment.scheduleId ? (
					<Link
						href={`/payments/recurring/${payment.scheduleId}`}
						className="w-fit font-bold"
					>
						↻ {t("partOfSchedule")}
					</Link>
				) : null}

				<p className="text-ink-700">
					{payment.remindersEnabled && payment.payerEmail
						? t("remindersOn", {
								email: payment.payerEmail,
							})
						: t("remindersOff")}
				</p>

				{notices === null ? (
					<LoadFailed />
				) : notices.length > 0 ? (
					<ol className="flex flex-col gap-1.5 border-l-2 border-ink pl-3">
						{notices.map((notice) => (
							<li
								key={`${notice.kind}-${notice.sentAt}`}
							>
								<span className="font-bold">
									{t(`kind.${notice.kind}`)}
								</span>{" "}
								<span className="text-ink-600">
									{format.dateTime(
										new Date(notice.sentAt),
										{
											dateStyle: "medium",
											timeStyle: "short",
										},
									)}
								</span>
							</li>
						))}
					</ol>
				) : null}
			</div>

			{payable ? (
				<div className="border-t-2 border-dashed border-paper-400 bg-paper-200 p-4">
					<ConfirmSubmit
						action={markPaidAction}
						fields={{ id: payment.id }}
						label={t("markPaid")}
						confirm={t("markPaidConfirm")}
						keep={t("keep")}
					/>
				</div>
			) : null}
		</Section>
	)
}
