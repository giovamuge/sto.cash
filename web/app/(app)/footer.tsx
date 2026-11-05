import { getTranslations } from "next-intl/server"

import { signOutAction } from "@/app/(app)/actions"
import { LanguageSwitcher } from "@/components/language-switcher"
import { SubmitButton } from "@/components/submit-button"

/**
 * The console's foot: who it is, the language switcher and sign out. Only
 * facts the console knows — there is no system status here, because nothing
 * reports one.
 */
export async function Footer() {
	const t = await getTranslations("nav")

	return (
		<footer className="mt-auto flex flex-wrap items-center justify-between gap-x-5 gap-y-2 border-t-2 border-ink bg-paper-250 px-6 py-3.5 text-xs text-ink-700">
			<span>
				{t("tagline")} · © {new Date().getFullYear()} sto.cash
			</span>
			<div className="flex items-center gap-3">
				<LanguageSwitcher />
				<form action={signOutAction}>
					<SubmitButton variant="ghost" size="xs">
						{t("signOut")}
					</SubmitButton>
				</form>
			</div>
		</footer>
	)
}
