"use client"

import Link from "next/link"
import { usePathname } from "next/navigation"
import { useTranslations } from "next-intl"

/**
 * The header's other door: from sign-in to sign-up and back, as the design
 * has it. It reads the path because the layout is shared by both pages.
 */
export function AuthHeaderLink() {
	const t = useTranslations("auth.frame")
	const signUp = usePathname() === "/signup"

	return (
		<span className="text-meta text-ink-600">
			{signUp ? t("haveAccount") : t("newHere")}{" "}
			<Link
				href={signUp ? "/signin" : "/signup"}
				className="font-bold text-ink underline decoration-2 underline-offset-[3px]"
			>
				{signUp ? t("signIn") : t("signUp")}
			</Link>
		</span>
	)
}
