import AxeBuilder from "@axe-core/playwright"
import { expect, test } from "@playwright/test"

/**
 * The key screens, each pinned twice: how it looks, and which accessibility
 * rules it breaks. The axe summary is a snapshot rather than a zero-violation
 * assertion so the baseline records today's debt; a change may only shrink it.
 */
const SCREENS = [
	{ name: "signin", path: "/signin", signedIn: false },
	{ name: "pay", path: "/pay/PAYX7K29Q4M", signedIn: false },
	{
		name: "pay-missing",
		path: "/pay/PAYNOTEXIST",
		signedIn: false,
	},
	{
		name: "home",
		path: "/",
		signedIn: true,
		token: "st_e2e_setup",
	},
	{ name: "payments", path: "/payments", signedIn: true },
	{ name: "review", path: "/payments/review", signedIn: true },
	{ name: "settings", path: "/settings", signedIn: true },
	{ name: "link", path: "/link", signedIn: true },
	{
		name: "recurring",
		path: "/payments/recurring",
		signedIn: true,
	},
	{ name: "signup", path: "/signup", signedIn: false },
	{ name: "verify-email", path: "/verify-email", signedIn: false },
	{
		name: "verify-email-signed-in",
		path: "/verify-email",
		signedIn: true,
	},
	{
		name: "forgot-password",
		path: "/forgot-password",
		signedIn: false,
	},
	{
		name: "forgot-password-sent",
		path: "/forgot-password?sent=1",
		signedIn: false,
	},
	{
		name: "reset-password",
		path: "/reset-password?token=pr_e2e",
		signedIn: false,
	},
	{ name: "public-link", path: "/giulia", signedIn: false },
	{
		name: "public-code",
		path: "/giulia/CORSO25?ref=ORD123&name=Mario%20Rossi",
		signedIn: false,
	},
	{ name: "codes", path: "/link/codes", signedIn: true },
	{ name: "code", path: "/link/codes/c1", signedIn: true },
	{ name: "payment", path: "/payments/p1", signedIn: true },
	{
		name: "payment-review",
		path: "/payments/p2",
		signedIn: true,
	},
	{ name: "request", path: "/payments/new", signedIn: true },
	{ name: "connect", path: "/inbox/connect", signedIn: true },
	{
		name: "connect-inbox",
		path: "/inbox/connect?mailbox=m2",
		signedIn: true,
	},
	{
		name: "connect-filter",
		path: "/inbox/connect?mailbox=m2&confirmed=1",
		signedIn: true,
	},
	{ name: "email", path: "/inbox/m1", signedIn: true },
	{ name: "forwarding", path: "/inbox/forwarding", signedIn: true },
	{
		name: "message",
		path: "/inbox/m2/messages/i1",
		signedIn: true,
	},
	{ name: "accounts", path: "/payout-methods", signedIn: true },
	{ name: "account", path: "/payout-methods/a1", signedIn: true },
	{
		name: "account-new",
		path: "/payout-methods/new",
		signedIn: true,
	},
	{ name: "inbox", path: "/inbox", signedIn: true },
	{
		name: "payment-missing",
		path: "/payments/nope",
		signedIn: true,
	},
	{
		name: "payment-error",
		path: "/payments/p-broken",
		signedIn: true,
	},
	{ name: "not-found", path: "/no/such/page", signedIn: true },
] as const

for (const screen of SCREENS) {
	test(screen.name, async ({ page, context, baseURL }) => {
		if (screen.signedIn) {
			await context.addCookies([
				{
					name: "stocash_session",
					value:
						"token" in screen ? screen.token : "st_e2e",
					url: baseURL!,
				},
			])
		}

		await page.goto(screen.path)
		// A segment streams in behind its loading.tsx skeleton; the page is
		// only what it will be once that skeleton is gone.
		await expect(page.locator('[aria-busy="true"]')).toHaveCount(
			0,
		)
		await page.evaluate(() => document.fonts.ready)

		await expect(page).toHaveScreenshot(`${screen.name}.png`, {
			fullPage: true,
		})

		// The wordmark is a logotype, which WCAG 1.4.3 exempts from text
		// contrast; axe checks its text regardless. Nothing else is excluded.
		const { violations } = await new AxeBuilder({ page })
			.withTags(["wcag2a", "wcag2aa", "wcag21aa", "wcag22aa"])
			.exclude('[role="img"][aria-label="sto.cash"]')
			.analyze()
		const summary = violations
			.map((v) => `${v.impact} ${v.id} ×${v.nodes.length}`)
			.sort()
			.join("\n")

		expect(summary).toMatchSnapshot(`${screen.name}-axe.txt`)
	})
}
