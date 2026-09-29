"use client"

import {
	useActionState,
	useEffect,
	useState,
	useTransition,
} from "react"
import { useTranslations } from "next-intl"

import {
	connectDirectAction,
	directPresetAction,
	type ConnectState,
} from "@/app/(app)/banks/connect/actions"
import { Submit } from "@/app/(app)/banks/connect/step-email"
import { Field, FormError, Input } from "@/components/ui/field"
import type { DirectPreset } from "@/lib/api/connected-mailboxes"

/**
 * Connecting an inbox directly. The address picks the server and the page
 * where that provider issues app passwords, so the only thing to type is the
 * sixteen letters Google shows — spaces and all; they are removed before use.
 *
 * What StoCash will and will not do is stated right above the button, since
 * this is the one place the user hands over a credential.
 */
export function DirectForm({ account }: { account?: string }) {
	const t = useTranslations("connect.direct")
	const [state, action] = useActionState<ConnectState, FormData>(
		connectDirectAction,
		{},
	)
	const [address, setAddress] = useState("")
	const [preset, setPreset] = useState<DirectPreset | null>(null)
	const [, startTransition] = useTransition()

	useEffect(() => {
		if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(address)) {
			return
		}
		const timer = window.setTimeout(() => {
			startTransition(async () =>
				setPreset(await directPresetAction(address)),
			)
		}, 400)
		return () => window.clearTimeout(timer)
	}, [address])

	const unknownHost = preset !== null && preset.host === null

	return (
		<form action={action} className="flex flex-col gap-4">
			{account ? (
				<input type="hidden" name="account" value={account} />
			) : null}

			<Field label={t("address")} htmlFor="direct-address">
				<Input
					id="direct-address"
					name="address"
					type="email"
					value={address}
					onChange={(event) =>
						setAddress(event.target.value.trim())
					}
					placeholder="mario.rossi@gmail.com"
					autoComplete="email"
					required
				/>
			</Field>

			{preset?.appPasswordHelp ? (
				<ol className="anim-pop flex list-decimal flex-col gap-1.5 rounded-[14px] bg-paper-200 p-3 pl-7 text-[12px]">
					<li>
						{t("step1")}{" "}
						<a
							href={preset.appPasswordHelp}
							target="_blank"
							rel="noopener noreferrer"
							className="font-bold"
						>
							{t("openAppPasswords")} ↗
						</a>
					</li>
					<li>{t("step2")}</li>
					<li>{t("step3")}</li>
				</ol>
			) : null}

			{unknownHost ? (
				<Field
					label={t("host")}
					hint={t("hostHint")}
					htmlFor="direct-host"
				>
					<Input
						id="direct-host"
						name="host"
						placeholder="imap.example.com"
						autoCapitalize="none"
						spellCheck={false}
						required
					/>
				</Field>
			) : null}

			<Field
				label={t("password")}
				hint={t("passwordHint")}
				htmlFor="direct-password"
			>
				<Input
					id="direct-password"
					name="password"
					type="password"
					autoComplete="off"
					placeholder="abcd efgh ijkl mnop"
					className="font-mono tracking-[0.1em]"
					required
				/>
			</Field>

			<ul className="flex flex-col gap-1 rounded-[14px] border-2 border-ink bg-paper-50 p-3 text-[11px]">
				<li>🔒 {t("promise.readOnly")}</li>
				<li>🔎 {t("promise.onlyMatching")}</li>
				<li>🗝 {t("promise.encrypted")}</li>
				<li>↩ {t("promise.revoke")}</li>
			</ul>

			<FormError messageKey={state.error} />
			<div className="flex justify-end">
				<Submit label={t("submit")} />
			</div>
		</form>
	)
}
