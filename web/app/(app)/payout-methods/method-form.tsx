"use client"

import {
	useActionState,
	useEffect,
	useEffectEvent,
	useState,
} from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import {
	savePayoutMethodAction,
	type MethodState,
} from "@/app/(app)/payout-methods/actions"
import {
	checkIban,
	IbanField,
} from "@/app/(app)/payout-methods/iban-field"
import { Button } from "@/components/ui/button"
import { Field, FormError, Input } from "@/components/ui/field"
import type { PayoutAccount } from "@/lib/api/payouts"
import { handleLink } from "@/lib/pay/links"
import { handleFromInput } from "@/lib/payouts/detect"
import type { PayoutMethodKind } from "@/lib/payouts/method"

const HANDLE_FIELD = {
	paypal: "payPalHandle",
	revolut: "revolutHandle",
	satispay: "satispayHandle",
} as const

/**
 * The fields one method needs, and nothing else — for adding and for editing.
 *
 * Only what cannot be inferred is asked: the bank comes from the IBAN, the
 * holder defaults to the user's own name, and the label defaults to the bank or
 * the service. The common case is therefore one paste and one press.
 */
export function MethodForm({
	kind,
	account,
	initialValue,
	defaultHolder,
	onDone,
}: {
	kind: PayoutMethodKind
	account?: PayoutAccount
	/** What the user pasted into the quick-add field, already recognised. */
	initialValue?: string
	defaultHolder?: string
	onDone: () => void
}) {
	const t = useTranslations("payoutMethods")
	const common = useTranslations("common")
	const [state, action] = useActionState<MethodState, FormData>(
		savePayoutMethodAction,
		{},
	)
	const [iban, setIban] = useState(
		account?.iban ?? initialValue ?? "",
	)
	const check = kind === "iban" ? checkIban(iban) : null
	const bankName = check?.bank?.name ?? null

	// Closes the form once a save lands; `saved` counts, so every save does.
	const onSaved = useEffectEvent(onDone)
	useEffect(() => {
		if (state.saved) {
			onSaved()
		}
	}, [state.saved])

	return (
		<form action={action} className="flex flex-col gap-3.5">
			{account ? (
				<input type="hidden" name="id" value={account.id} />
			) : null}
			<input
				type="hidden"
				name="defaultName"
				value={t(`kind.${kind}`)}
			/>

			{kind === "iban" ? (
				<IbanField
					iban={iban}
					onIbanChange={setIban}
					initialHolder={
						account?.holderName ?? defaultHolder ?? ""
					}
					initialBic={account?.bic ?? ""}
				/>
			) : (
				<HandleField
					kind={kind}
					initial={
						initialValue ??
						(account
							? account[HANDLE_FIELD[kind]]
							: "") ??
						""
					}
				/>
			)}

			<Field
				label={t("displayName")}
				htmlFor={`displayName-${account?.id ?? kind}`}
				optional={common("optional")}
			>
				<Input
					id={`displayName-${account?.id ?? kind}`}
					name="displayName"
					defaultValue={account?.displayName ?? ""}
					placeholder={bankName ?? t(`kind.${kind}`)}
					autoComplete="off"
				/>
			</Field>

			<FormError messageKey={state.error} />

			<div className="flex flex-wrap justify-end gap-2">
				<Button
					type="button"
					variant="ghost"
					size="sm"
					onClick={onDone}
				>
					{common("cancel")}
				</Button>
				<Submit
					disabled={check !== null && !check.valid}
					label={account ? common("save") : t("add.submit")}
				/>
			</div>
		</form>
	)
}

/**
 * One field for a handle, whatever form it is pasted in, with the link it will
 * produce shown underneath — and openable, so the user can check it lands on
 * their own profile before a payer ever does.
 */
function HandleField({
	kind,
	initial,
}: {
	kind: Exclude<PayoutMethodKind, "iban">
	initial: string
}) {
	const t = useTranslations("payoutMethods")
	const [value, setValue] = useState(initial)
	const handle = handleFromInput(value)
	const link = handle ? handleLink(kind, handle) : null

	return (
		<Field
			label={t(`${kind}Handle`)}
			hint={t(`${kind}HandleHint`)}
			htmlFor={`handle-${kind}`}
		>
			<Input
				id={`handle-${kind}`}
				name={HANDLE_FIELD[kind]}
				value={value}
				onChange={(event) => setValue(event.target.value)}
				placeholder={t(`${kind}Placeholder`)}
				autoComplete="off"
				autoCapitalize="none"
				spellCheck={false}
				autoFocus
				required
			/>
			{link ? (
				<a
					href={link}
					target="_blank"
					rel="noreferrer noopener"
					className="w-fit font-mono text-[11px] font-bold text-moss"
				>
					✓ {link.replace(/^https:\/\/(www\.)?/, "")} ↗
				</a>
			) : null}
		</Field>
	)
}

function Submit({
	label,
	disabled,
}: {
	label: string
	disabled: boolean
}) {
	const { pending } = useFormStatus()

	return (
		<Button
			type="submit"
			size="sm"
			disabled={pending || disabled}
			className={pending ? "anim-busy" : undefined}
		>
			{label} →
		</Button>
	)
}
