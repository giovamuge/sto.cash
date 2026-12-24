import {
	expect,
	test,
	type Browser,
	type Page,
} from "@playwright/test"

import { startFakeMail } from "./fake-mail"
import { signUp, worker } from "./owner"

/** A stranger opens the public link and asks to pay; the payment's page. */
async function askToPay(browser: Browser, url: string) {
	const payer = await (await browser.newContext()).newPage()
	await payer.goto(url)
	await payer
		.getByRole("button", { name: "Ottieni le coordinate" })
		.click()
	await payer.waitForURL(/\/pay\/PAY[0-9A-Z]{8}/)
	return {
		payer,
		token: payer.url().match(/PAY[0-9A-Z]{8}/)![0],
	}
}

const staysWaiting = async (payer: Page) => {
	await payer.reload()
	await expect(payer.getByText("In attesa")).toBeVisible()
}

/**
 * Money asked for by a link anyone can open: what may not settle it, and what
 * is left to the owner.
 */
test("a public code, a reversal and a doubtful transfer", async ({
	page,
	browser,
	request: api,
}) => {
	test.setTimeout(120_000)
	const post = startFakeMail()
	const owner = await signUp(page, api, "Marta Prova")
	const slug = `marta-${Date.now()}`
	await owner.call("PUT", "/profile/", {
		slug,
		displayName: "Marta Prova",
		payoutAccountIds: [owner.accountId],
		isPublished: true,
	})
	await owner.call("POST", "/payment-codes", {
		code: "CORSO40",
		title: "Quota corso",
		amount: 40,
		currency: "EUR",
		maxQuantity: 1,
	})

	// The amount in the address is ignored: the owner sets the price.
	const first = await askToPay(
		browser,
		`/${slug}/corso40?ref=ORD1&name=Primo%20Iscritto&email=primo@example.com&amount=1`,
	)
	const second = await askToPay(
		browser,
		`/${slug}/CORSO40?ref=ORD2&name=Seconda%20Iscritta`,
	)

	await test.step("the payer is asked for the owner's price", async () => {
		await expect(
			first.payer.getByRole("main").last(),
		).toContainText("40,00")
		expect(second.token).not.toBe(first.token)
	})

	await test.step("a reversal pays nothing: it is asked about, and dismissed", async () => {
		await owner.bankWrites(
			"Storno di un bonifico",
			`Il bonifico di 40,00 EUR è stato stornato.\nCausale: ${first.token}`,
		)
		await first.payer.reload()
		await expect(
			first.payer.getByText("Da verificare"),
		).toBeVisible()

		await page.goto("/payments/review")
		await page
			.getByRole("button", { name: /^Non è questo/ })
			.click()
		await expect(page.getByText("Tutto in ordine")).toBeVisible()
		await staysWaiting(first.payer)
	})

	await test.step("a transfer that fits two requests is left to the owner", async () => {
		await owner.bankWrites(
			"Bonifico in entrata",
			"Hai ricevuto un bonifico di 40,00 EUR da Carlo Neri.",
		)
		await page.goto("/payments/review")
		const confirm = page.getByRole("button", {
			name: /^Conferma pagato/,
		})
		await expect(confirm).toHaveCount(2)

		await page
			.getByRole("button", {
				name: /^Conferma pagato.*Primo Iscritto/,
			})
			.click()
		await expect(confirm).toHaveCount(1)
		await page
			.getByRole("button", {
				name: /^Non è questo.*Seconda Iscritta/,
			})
			.click()
		await expect(page.getByText("Tutto in ordine")).toBeVisible()

		await first.payer.reload()
		await expect(
			first.payer
				.getByRole("status")
				.filter({ hasText: "già stato incassato" }),
		).toBeVisible()
		await staysWaiting(second.payer)
	})

	await test.step("the public form promised no mail, and sends none", async () => {
		await worker("collect")
		expect(
			post.mails.filter(
				(mail) => mail.to === "primo@example.com",
			),
		).toHaveLength(0)
	})

	post.server.close()
})
