"use client"

import { useActionState } from "react"
import { useTranslations } from "next-intl"

import {
	AccountChecklist,
	type ChecklistAccount,
} from "@/app/(app)/link/account-checklist"
import { saveProfileAction } from "@/app/(app)/link/actions"
import type { FormState } from "@/lib/form"
import { PasscodeField } from "@/app/(app)/link/passcode-field"
import { SlugField } from "@/app/(app)/link/slug-field"
import { toSlug } from "@/lib/link/slug"
import { StepPanel, useSteps } from "@/components/wizard"
import { Button } from "@/components/ui/button"
import { SubmitButton } from "@/components/submit-button"
import { Field, FormError, Input } from "@/components/ui/field"
import { Stepper } from "@/components/ui/stepper"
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
	accounts: readonly ChecklistAccount[]
	defaultName: string
	origin: string
}) {
	const t = useTranslations("link")
	const common = useTranslations("common")
	const [state, action] = useActionState<FormState, FormData>(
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
			className="section-shell"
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
				/>
			) : null}

			<StepPanel
				step={step}
				index={0}
				always={!wizard}
				className="gap-4"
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
			</StepPanel>

			<StepPanel
				step={step}
				index={1}
				always={!wizard}
				className={cn(
					"gap-4",
					!wizard &&
						"border-t-2 border-dashed border-paper-400",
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
					<label className="flex items-center gap-2 text-meta font-bold">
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
			</StepPanel>

			<StepPanel
				step={step}
				index={2}
				always={!wizard}
				className={cn(
					"gap-4",
					!wizard &&
						"border-t-2 border-dashed border-paper-400",
				)}
			>
				<PasscodeField
					hasPasscode={profile?.requiresPasscode ?? false}
				/>
			</StepPanel>

			<div className="flex flex-col gap-3 px-4 pb-5 sm:px-6">
				<FormError messageKey={state.error} />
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
