import Link from "next/link"
import { getTranslations } from "next-intl/server"
import { SubmitButton } from "@/components/submit-button"

import { signOutAction } from "@/app/(app)/actions"
import { Button } from "@/components/ui/button"
import { Card } from "@/components/ui/card"

/**
 * What the console shows when the API cannot be reached at all.
 *
 * It is rendered by the layout rather than raised to an error boundary,
 * because the boundary cannot catch it: `(app)` is a route group, so
 * `(app)/layout.tsx` sits in the root segment, and an `error.tsx` never wraps
 * the layout of its own segment. Left to bubble, this reaches Next's built-in
 * error document — no styles, no translation, no way back.
 *
 * Handling it here also keeps what matters: a Server Component still has the
 * catalog, so the one screen a user sees when the service is down is in their
 * own language.
 *
 * It offers to sign out as well as to retry, and that is not a courtesy: with
 * the API unreachable nothing can tell a stale session from a good one, so
 * this screen is where a visitor holding a dead cookie would otherwise be
 * stuck. Signing out revokes server-side if it can and drops the cookie either
 * way, which is the one action here that works while the API is down.
 */
export async function ServiceUnavailable() {
	const t = await getTranslations("common")

	return (
		<main className="mx-auto flex min-h-dvh max-w-lg items-center px-4">
			<Card className="w-full space-y-5">
				<div className="space-y-2">
					<h1 className="text-xl font-extrabold">
						{t("unavailableTitle")}
					</h1>
					<p className="text-sm text-ink-700">
						{t("unavailableBody")}
					</p>
				</div>

				<div className="flex flex-wrap items-center gap-3">
					<Link href="/payments">
						<Button>{t("retry")} →</Button>
					</Link>

					<form action={signOutAction}>
						<SubmitButton variant="outline">
							{t("signOut")}
						</SubmitButton>
					</form>
				</div>
			</Card>
		</main>
	)
}
