"use client"

import { useActionState, useState } from "react"
import { useFormStatus } from "react-dom"
import { useTranslations } from "next-intl"

import { AccountChecklist } from "@/app/(app)/link/account-checklist"
import {
	saveProfileAction,
	type ProfileState,
} from "@/app/(app)/link/actions"
import { PasscodeField } from "@/app/(app)/link/passcode-field"
import { SlugField, toSlug } from "@/app/(app)/link/slug-field"
import { Button } from "@/components/ui/button"
import { Field, FormError, Input } from "@/components/ui/field"
import { Stepper } from "@/components/ui/stepper"
import type { PayoutAccount } from "@/lib/api/payouts"
import type { Profile } from "@/lib/api/profile"
import { cn } from "@/lib/cn"

/**
 * The public profile's settings. On a first setup they are asked one step at
 * a time — the name of the link, what it shows, whether it asks for a code —
 * because each is a decision on its own. Once it exists, everything is on one
 * screen, since editing is about changing one thing and saving.
 */
export function ProfileForm({
	profile,
	accounts,
	defaultName,
	origin,
}: {
	profile: Profile | null
	accounts: readonly PayoutAccount[]
	defaultName: string
	origin: string
}) {
	const t = useTranslations("link")
	const common = useTranslations("common")
	const [state, action] = useActionState<ProfileState, FormData>(
		saveProfileAction,
		{},
	)
	const wizard = profile === null
	const [step, setStep] = useState(0)
	const shown = (index: number) => !wizard || step === index

	return (
		<form
			action={action}
			className="section-shell"
			onKeyDown={(event) => {
				// Enter moves through the steps instead of saving half a setup.
				if (
					wizard &&
					step < 2 &&
					event.key === "Enter" &&
					event.target instanceof HTMLInputElement
				) {
					event.preventDefault()
					setStep(step + 1)
				}
			}}
		>
			{wizard ? (
				<Stepper
					steps={[
						t("steps.link"),
						t("steps.show"),
						t("steps.protect"),
					]}
					current={step}
				/>
			) : null}

			<div
				className={cn(
					"flex flex-col gap-4 p-4 sm:p-6",
					!shown(0) && "hidden",
				)}
			>
				<SlugField
					initial={profile?.slug ?? toSlug(defaultName)}
					origin={origin}
					unchanged={profile?.slug}
				/>
				<Field
					label={t("displayName")}
					hint={t("displayNameHint")}
					htmlFor="displayName"
				>
					<Input
						id="displayName"
						name="displayName"
						defaultValue={
							profile?.displayName ?? defaultName
						}
						maxLength={70}
						required
					/>
				</Field>
			</div>

			<div
				className={cn(
					"flex flex-col gap-4 p-4 sm:p-6",
					!wizard &&
						"border-t-2 border-dashed border-paper-400",
					!shown(1) && "hidden",
				)}
			>
				<AccountChecklist
					accounts={accounts}
					selected={profile?.payoutAccountIds ?? null}
				/>
				<Field
					label={t("message")}
					hint={t("messageHint")}
					htmlFor="message"
					optional={common("optional")}
				>
					<Input
						id="message"
						name="message"
						defaultValue={profile?.message ?? ""}
						maxLength={280}
						placeholder={t("messagePlaceholder")}
					/>
				</Field>
				{wizard ? null : (
					<label className="flex items-center gap-2 text-xs font-bold">
						<input
							type="hidden"
							name="isPublished"
							value="off"
						/>
						<input
							type="checkbox"
							name="isPublished"
							value="on"
							defaultChecked={profile.isPublished}
							className="h-4 w-4 accent-ink"
						/>
						{t("published")}
					</label>
				)}
			</div>

			<div
				className={cn(
					"flex flex-col gap-4 p-4 sm:p-6",
					!wizard &&
						"border-t-2 border-dashed border-paper-400",
					!shown(2) && "hidden",
				)}
			>
				<PasscodeField
					hasPasscode={profile?.requiresPasscode ?? false}
				/>
			</div>

			<div className="flex flex-col gap-3 px-4 pb-5 sm:px-6">
				<FormError messageKey={state.error} />
				<div className="flex justify-between gap-2">
					{wizard && step > 0 ? (
						<Button
							type="button"
							variant="ghost"
							onClick={() => setStep(step - 1)}
						>
							← {common("back")}
						</Button>
					) : (
						<span />
					)}
					{wizard && step < 2 ? (
						<Button
							type="button"
							onClick={() => setStep(step + 1)}
						>
							{t("next")} →
						</Button>
					) : (
						<Submit
							label={
								wizard ? t("create") : common("save")
							}
						/>
					)}
				</div>
			</div>
		</form>
	)
}

function Submit({ label }: { label: string }) {
	const { pending } = useFormStatus()

	return (
		<Button
			type="submit"
			disabled={pending}
			className={pending ? "anim-busy" : undefined}
		>
			{label} →
		</Button>
	)
}
