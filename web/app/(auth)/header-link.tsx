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
	const pathname = usePathname()
	const signUp = pathname === "/signup"

	// Confirming an address is done by someone who already has an account.
	if (pathname === "/verify-email") {
		return null
	}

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
