"use client"

import { useEffect, useRef } from "react"
import { useTranslations } from "next-intl"

import { Button, ButtonLink } from "@/components/ui/button"
import { Card } from "@/components/ui/card"

/**
 * What an error boundary shows in place of a page that threw.
 *
 * It says nothing about the cause: in production a Server Component's error
 * reaches the client as a generic message and a digest, on purpose. Retrying
 * re-renders the segment, which is what fixes the transient case; `home` is
 * only offered inside the console, never to a payer who has no account.
 */
export function RouteError({
	retry,
	home,
}: {
	retry: () => void
	home?: string
}) {
	const t = useTranslations("routeError")
	const heading = useRef<HTMLHeadingElement>(null)

	// The control that had focus went down with the page it was on.
	useEffect(() => {
		heading.current?.focus()
	}, [])

	return (
		<Card
			role="alert"
			className="mx-auto my-10 w-full max-w-lg space-y-5"
		>
			<div className="space-y-2">
				<h1
					ref={heading}
					tabIndex={-1}
					className="text-display-xs font-extrabold focus:outline-none"
				>
					{t("title")}
				</h1>
				<p className="text-sm text-ink-700">{t("body")}</p>
			</div>
			<div className="flex flex-wrap items-center gap-3">
				<Button onClick={retry}>{t("retry")}</Button>
				{home ? (
					<ButtonLink href={home} variant="outline">
						{t("home")}
					</ButtonLink>
				) : null}
			</div>
		</Card>
	)
}
