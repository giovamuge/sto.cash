import { expect, test } from "@playwright/test"

/**
 * What a screenshot cannot show: where focus goes and what a screen reader is
 * told. Desktop only — the behaviour does not depend on the width, and the
 * skip link has nothing to skip under the mobile tab bar.
 */
test.beforeEach(async ({ context, baseURL }, testInfo) => {
	test.skip(testInfo.project.name !== "desktop")
	await context.addCookies([
		{ name: "stocash_session", value: "st_e2e", url: baseURL! },
	])
})

test("the first Tab offers to skip the sidebar", async ({ page }) => {
	await page.goto("/payments")
	await page.keyboard.press("Tab")

	const skip = page.getByRole("link", { name: "Vai al contenuto" })
	await expect(skip).toBeFocused()
	await skip.press("Enter")
	await expect(page.locator("main#content")).toBeFocused()
})

test("sections are headings, filters say which is active", async ({
	page,
}) => {
	await page.goto("/payments")

	await expect(
		page.getByRole("region", { name: "LE TUE RICHIESTE" }),
	).toBeVisible()
	const filters = page.getByRole("navigation", {
		name: "Filtra per stato",
	})
	await expect(
		filters.getByRole("link", { name: "Tutti" }),
	).toHaveAttribute("aria-current", "page")
})

test("the wizard says what is missing instead of disabling Next", async ({
	page,
}) => {
	await page.goto("/payments/new")
	const amount = page.getByLabel("Quanto ti devono")

	await page.getByRole("button", { name: "Avanti →" }).click()
	await expect(amount).toBeFocused()
	await expect(amount).toHaveAttribute("aria-invalid", "true")
	await expect(amount).toHaveAccessibleDescription(
		"Inserisci un importo maggiore di zero.",
	)

	await amount.fill("12,50")
	await expect(amount).not.toHaveAttribute("aria-invalid", "true")
	await page.getByText("Ogni mese").click()
	await page.getByRole("button", { name: "Avanti →" }).click()
	await expect(page.getByLabel("Primo pagamento il")).toBeFocused()
})

test("going back puts focus on the amount", async ({ page }) => {
	await page.goto("/payments/new")
	await page.getByLabel("Quanto ti devono").fill("12,50")
	await page.getByRole("button", { name: "Avanti →" }).click()

	await page.getByRole("button", { name: /Indietro/ }).click()
	await expect(page.getByLabel("Quanto ti devono")).toBeFocused()
})
