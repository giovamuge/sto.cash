import Link from "next/link"
import { getTranslations } from "next-intl/server"

import { Accounts } from "@/components/home/accounts"
import { Checklist } from "@/components/home/checklist"
import { PersonalLink } from "@/components/home/personal-link"
import { Ledger } from "@/app/(app)/payments/ledger"
import { Panel } from "@/app/(app)/payments/panel"
import { ReviewBanner } from "@/app/(app)/payments/review-banner"
import { textActionClasses } from "@/components/ui/form-rows"
import { ButtonLink } from "@/components/ui/button"
import { PageBody, PageHeader } from "@/components/ui/page-header"
import { me } from "@/lib/api/auth"
import { listConnectedMailboxes } from "@/lib/api/connected-mailboxes"
import { listNotificationSources } from "@/lib/api/notification-sources"
import { listPayments } from "@/lib/api/payments"
import { listPayoutAccounts } from "@/lib/api/payouts"
import { getProfile } from "@/lib/api/profile"
import { getSummary } from "@/lib/api/summary"
import { todoOf } from "@/lib/home/todo"
import { publicUrl } from "@/lib/public-url"

const LATEST = 10

/**
 * Where the console opens: what is left to set up, the accounts, the personal
 * link and the latest requests. Accounts and requests are what the page is
 * about; everything else only decorates it, so a failure there is read as
 * "unknown" and never as "missing".
 */
export default async function HomePage() {
	const t = await getTranslations("home")

	const [
		user,
		page,
		accounts,
		summary,
		mailboxes,
		sources,
		profile,
	] = await Promise.all([
		me(),
		listPayments({ limit: LATEST }),
		listPayoutAccounts(),
		getSummary().catch(() => null),
		listConnectedMailboxes().catch(() => undefined),
		listNotificationSources().catch(() => undefined),
		getProfile().catch(() => undefined),
	])

	const todo = todoOf({
		user,
		accounts,
		mailboxes,
		sources,
		profile,
	})
	const toReview = summary?.needingReview ?? 0
	const firstName = user.displayName?.trim().split(/\s+/)[0]

	return (
		<>
			<PageHeader
				eyebrow={
					firstName
						? t("greeting", { name: firstName })
						: t("greetingPlain")
				}
				title={t("title")}
				aside={
					<ButtonLink href="/payments/new">
						+ {t("newRequest")}
					</ButtonLink>
				}
			/>

			<PageBody>
				{todo.missing.length > 0 ? (
					<Checklist todo={todo} />
				) : null}

				<Accounts
					accounts={accounts}
					sources={sources ?? []}
					mailboxes={mailboxes ?? []}
				/>

				{profile?.isPublished ? (
					<PersonalLink
						url={publicUrl(`/${profile.slug}`)}
					/>
				) : null}

				{toReview > 0 ? (
					<ReviewBanner count={toReview} />
				) : null}

				<Panel labelledBy="requests-title">
					<div className="flex flex-wrap items-center justify-between gap-2.5 py-3">
						<h2
							id="requests-title"
							className="text-title font-bold"
						>
							{t("requestsTitle")}
						</h2>
						<Link
							href="/payments"
							className={textActionClasses}
						>
							{t("seeAllRequests")} ›
						</Link>
					</div>
					<Ledger
						payments={page.items}
						accounts={accounts}
					/>
				</Panel>
			</PageBody>
		</>
	)
}
