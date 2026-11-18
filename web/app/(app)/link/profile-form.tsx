"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	AccountChecklist,
	type ChecklistAccount,
} from "@/app/(app)/link/account-checklist"
import {
	saveProfileAction,
	type ProfileState,
} from "@/app/(app)/link/actions"
import { PasscodeField } from "@/app/(app)/link/passcode-field"
import { SlugField } from "@/app/(app)/link/slug-field"
import { toSlug } from "@/lib/link/slug"
import { StepPanel, useSteps } from "@/components/wizard"
import { Button } from "@/components/ui/button"
import { SubmitButton } from "@/components/submit-button"
import { FormError, FormSuccess } from "@/components/ui/field"
import {
	FormGroup,
	FormRow,
	rowInputClasses,
} from "@/components/ui/form-rows"
import { Stepper } from "@/components/ui/stepper"
import type { Profile } from "@/lib/api/profile"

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
	host,
}: {
	profile: Profile | null
	accounts: readonly ChecklistAccount[]
	defaultName: string
	/** The public address the link lives under, without the scheme. */
	host: string
}) {
	const t = useTranslations("link")
	const common = useTranslations("common")
	const [state, action] = useActionState<ProfileState, FormData>(
		saveProfileAction,
		{},
	)
	const wizard = profile === null
	const { step, form, goTo, currentStepValid, advanceOnEnter } =
		useSteps(2)

	function next() {
		if (currentStepValid()) {
			goTo(step + 1)
		}
	}

	return (
		<form
			ref={form}
			action={action}
			// Enter moves through the steps instead of saving half a setup.
			onKeyDown={
				wizard
					? (event) => advanceOnEnter(event, next)
					: undefined
			}
		>
			{wizard ? (
				<Stepper
					steps={[
						t("steps.link"),
						t("steps.show"),
						t("steps.protect"),
					]}
					current={step}
					// Edge to edge across the panel's px-5 (link/page.tsx).
					className="-mx-5"
				/>
			) : null}

			<StepPanel
				step={step}
				index={0}
				always={!wizard}
				className="p-0 sm:p-0"
			>
				<FormGroup title={t("address")} first={wizard}>
					<SlugField
						initial={profile?.slug ?? toSlug(defaultName)}
						host={host}
						unchanged={profile?.slug}
					/>
					<FormRow
						label={t("displayName")}
						htmlFor="displayName"
						hintId="displayName-hint"
						hint={t("displayNameHint")}
					>
						<input
							id="displayName"
							name="displayName"
							defaultValue={
								profile?.displayName ?? defaultName
							}
							maxLength={70}
							required
							aria-describedby="displayName-hint"
							className={rowInputClasses}
						/>
					</FormRow>
				</FormGroup>
			</StepPanel>

			<StepPanel
				step={step}
				index={1}
				always={!wizard}
				className="p-0 sm:p-0"
			>
				<AccountChecklist
					accounts={accounts}
					selected={profile?.payoutAccountIds ?? null}
				/>
				<FormGroup title={t("message")}>
					<FormRow
						label={t("message")}
						htmlFor="message"
						hintId="message-hint"
						hint={t("messageHint")}
					>
						<input
							id="message"
							name="message"
							defaultValue={profile?.message ?? ""}
							maxLength={280}
							placeholder={t("messagePlaceholder")}
							aria-describedby="message-hint"
							className={rowInputClasses}
						/>
					</FormRow>
					{wizard ? null : (
						<FormRow label={t("row.visibility")}>
							<label className="flex items-center gap-2 text-body font-semibold">
								<input
									type="hidden"
									name="isPublished"
									value="off"
								/>
								<input
									type="checkbox"
									name="isPublished"
									value="on"
									defaultChecked={
										profile.isPublished
									}
									className="h-5 w-5 accent-ink"
								/>
								{t("published")}
							</label>
						</FormRow>
					)}
				</FormGroup>
			</StepPanel>

			<StepPanel
				step={step}
				index={2}
				always={!wizard}
				className="p-0 sm:p-0"
			>
				<FormGroup title={t("row.access")}>
					<PasscodeField
						hasPasscode={
							profile?.requiresPasscode ?? false
						}
					/>
				</FormGroup>
			</StepPanel>

			<div className="flex flex-col gap-3 border-t-1.5 border-paper-300 pt-4">
				<FormError messageKey={state.error} />
				<FormSuccess>
					{state.saved ? `✓ ${t("saved")}` : null}
				</FormSuccess>
				<div className="flex justify-between gap-2">
					{wizard && step > 0 ? (
						<Button
							type="button"
							variant="ghost"
							onClick={() => goTo(step - 1)}
						>
							← {common("back")}
						</Button>
					) : (
						<span />
					)}
					{wizard && step < 2 ? (
						<Button type="button" onClick={next}>
							{t("next")} →
						</Button>
					) : (
						<SubmitButton>
							{wizard ? t("create") : common("save")} →
						</SubmitButton>
					)}
				</div>
			</div>
		</form>
	)
}
