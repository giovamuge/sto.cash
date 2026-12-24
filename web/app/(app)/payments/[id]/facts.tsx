import { getFormatter, getTranslations } from "next-intl/server"

import { CopyButton } from "@/components/copy-button"
import { formatMoment } from "@/lib/format"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { Payment } from "@/lib/api/types"

/**
 * What is known about the request, one fact per hairline row: the label in
 * grey, the value in semibold (mono when it is read character by character),
 * and "Copia" where it is worth copying.
 */
export async function Facts({
	payment,
	account,
}: {
	payment: Payment
	account?: PayoutAccount
}) {
	const t = await getTranslations("payments")
	const common = await getTranslations("common")
	const format = await getFormatter()

	const rows: {
		key: string
		label: string
		value: string
		mono?: boolean
		copy?: boolean
	}[] = [
		{
			key: "token",
			label: t("token"),
			value: payment.token,
			mono: true,
			copy: true,
		},
		...(account
			? [
					{
						key: "account",
						label: t("account"),
						value: account.displayName,
					},
				]
			: []),
		...(payment.description
			? [
					{
						key: "description",
						label: t("description"),
						value: payment.description,
					},
				]
			: []),
		{
			key: "created",
			label: t("created"),
			value: formatMoment(format, payment.createdAt),
		},
		{
			key: "expires",
			label: t("expires"),
			value: formatMoment(format, payment.expiresAt),
		},
		...(payment.paidAt
			? [
					{
						key: "paidAt",
						label: t("paidAt"),
						value: formatMoment(format, payment.paidAt),
					},
				]
			: []),
		...(payment.evidence
			? [
					{
						key: "evidence",
						label: t("evidence"),
						value: t(`evidence${payment.evidence}`),
					},
				]
			: []),
		...(payment.expectedPayerIban
			? [
					{
						key: "iban",
						label: t("expectedIban"),
						value: payment.expectedPayerIban,
						mono: true,
					},
				]
			: []),
	]

	return (
		<dl>
			{rows.map((row) => (
				<div
					key={row.key}
					className="flex items-center gap-3 border-b-1.5 border-paper-300 py-2.5"
				>
					<dt className="w-24 shrink-0 text-meta text-ink-600">
						{row.label}
					</dt>
					<dd className="flex min-w-0 flex-1 items-center gap-3">
						<span
							className={
								row.mono
									? "min-w-0 flex-1 truncate font-mono text-meta font-semibold"
									: "min-w-0 flex-1 truncate text-meta font-semibold"
							}
						>
							{row.value}
						</span>
						{row.copy ? (
							<CopyButton
								value={row.value}
								label={common("copy")}
								copiedLabel={common("copied")}
								accessibleLabel={common("copyNamed", {
									name: row.label,
								})}
								variant="ghost"
								size="xs"
							/>
						) : null}
					</dd>
				</div>
			))}
		</dl>
	)
}
