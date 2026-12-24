import { expect, test } from "@playwright/test"

/**
 * Hosted checkout: the payer page leads back to the integrator's site, and
 * once the payment is in, goes there on its own.
 */
test.beforeEach(async ({}, testInfo) => {
	test.skip(testInfo.project.name !== "desktop")
})

test("a waiting checkout offers the way back without paying", async ({
	page,
}) => {
	await page.goto("/pay/PAYCHECKOUT2")

	const back = page.getByRole("link", {
		name: "Torna a shop.example senza pagare",
	})
	await expect(back).toHaveAttribute(
		"href",
		"https://shop.example/cart",
	)
})

test("a paid checkout returns the payer to the site", async ({
	page,
}) => {
	await page.route("https://shop.example/**", (route) =>
		route.fulfill({
			body: "<h1>Grazie</h1>",
			contentType: "text/html",
		}),
	)
	await page.goto("/pay/PAYCHECKOUT3")

	await expect(page.getByRole("status")).toContainText(
		"shop.example",
	)
	await page.waitForURL("https://shop.example/thanks", {
		timeout: 10_000,
	})
})
