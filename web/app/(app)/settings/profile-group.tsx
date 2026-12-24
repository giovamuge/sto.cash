import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { PROFILE_FORM } from "@/app/(app)/settings/profile-form"
import { CopyText } from "@/components/copy-text"
import { LanguageSwitcher } from "@/components/language-switcher"
import { StatusLabel } from "@/components/ui/badge"
import {
	FormGroup,
	FormRow,
	rowInputClasses,
	textActionClasses,
} from "@/components/ui/form-rows"
import type { me } from "@/lib/api/auth"
import { publicUrl } from "@/lib/public-url"

/** Who the owner is, and the addresses that are theirs: link and forwarding. */
export async function ProfileGroup({
	user,
	slug,
	forwarding,
}: {
	user: Awaited<ReturnType<typeof me>>
	slug: string | null
	forwarding: string | null
}) {
	const t = await getTranslations("settings")
	const common = await getTranslations("common")
	const link = slug
		? publicUrl(`/${slug}`).replace(/^https?:\/\//, "")
		: null

	return (
		<FormGroup first title={t("profile")}>
			<FormRow label={t("displayName")} htmlFor="displayName">
				<input
					id="displayName"
					name="displayName"
					form={PROFILE_FORM}
					defaultValue={user.displayName ?? ""}
					autoComplete="name"
					className={rowInputClasses}
				/>
			</FormRow>

			<FormRow label={t("email")}>
				<span className="min-w-0 flex-1 basis-52 break-all px-2.5 font-semibold">
					{user.email}
				</span>
				<StatusLabel
					tone={user.emailVerified ? "paid" : "pending"}
				>
					{user.emailVerified
						? t("emailVerified")
						: t("emailNotVerified")}
				</StatusLabel>
			</FormRow>

			<FormRow label={t("personalLink")} className="py-2.5">
				{link ? (
					<>
						<span className="min-w-0 flex-1 basis-40 break-all font-mono text-meta font-bold">
							{link}
						</span>
						<CopyText
							value={publicUrl(`/${slug}`)}
							label={common("copy")}
							copiedLabel={common("copied")}
							accessibleLabel={common("copyNamed", {
								name: t("personalLink"),
							})}
						/>
					</>
				) : (
					<span className="min-w-0 flex-1 basis-40 text-meta text-ink-600">
						{t("noLink")}
					</span>
				)}
				<Link href="/link" className={textActionClasses}>
					{t("manage")}
					<span className="sr-only">
						{" "}
						{t("personalLink")}
					</span>
				</Link>
			</FormRow>

			{forwarding ? (
				<FormRow
					label={t("forwardingAddress")}
					className="py-2.5"
				>
					<span className="min-w-0 flex-1 basis-40 break-all font-mono text-meta font-bold">
						{forwarding}
					</span>
					<Link href="/inbox" className={textActionClasses}>
						{t("manage")}
						<span className="sr-only">
							{" "}
							{t("forwardingAddress")}
						</span>
					</Link>
					<CopyText
						value={forwarding}
						label={common("copy")}
						copiedLabel={common("copied")}
						accessibleLabel={common("copyNamed", {
							name: t("forwardingAddress"),
						})}
					/>
				</FormRow>
			) : null}

			<FormRow label={common("language")}>
				<LanguageSwitcher />
			</FormRow>
		</FormGroup>
	)
}
