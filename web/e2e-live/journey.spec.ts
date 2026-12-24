import { expect, test, type Page } from "@playwright/test"

import { startFakeBank } from "./fake-bank"
import { IBAN, signUp, worker } from "./owner"

/** Creates a request in the console; its page and the payer's token. */
async function request(page: Page, amount: string) {
	await page.goto("/payments/new")
	await page.getByLabel("Importo").fill(amount)
	await page.getByRole("button", { name: "Crea richiesta" }).click()
	await page.waitForURL(/\/payments\/[0-9a-f-]{36}/)
	const token = (await page.locator("main").innerText()).match(
		/PAY-?[0-9A-Z]{8}/,
	)?.[0]
	expect(token).toBeTruthy()
	return { url: page.url(), token: token!.replace("-", "") }
}

/** What the request's page says settled it; shown once per layout. */
const provedBy = (page: Page, evidence: string) =>
	expect(
		page.getByText(evidence).filter({ visible: true }).first(),
	).toBeVisible()

/**
 * An owner's whole life with sto.cash: sign up, add an account, ask for
 * money, be told by the bank's email, then by the bank itself.
 */
test("from sign-up to paid, by email and by the bank's ledger", async ({
	page,
	browser,
	request: api,
}) => {
	test.setTimeout(120_000)
	const bank = startFakeBank(IBAN)
	const owner = await signUp(page, api, "Giulia Prova")

	const first = await request(page, "25")
	const second = await request(page, "25")

	await test.step("the payer sees the transfer arrive", async () => {
		const payer = await (await browser.newContext()).newPage()
		await payer.clock.install()
		await payer.goto(`/pay/${first.token}`)
		await expect(payer.getByText("In attesa")).toBeVisible()

		await owner.bankWrites(
			"Bonifico in entrata",
			`Hai ricevuto un bonifico di 25,00 EUR da Mario Rossi.\nCausale: ${first.token}`,
		)
		await payer.clock.runFor(20_000)
		await expect(
			payer
				.getByRole("status")
				.filter({ hasText: "già stato incassato" }),
		).toBeVisible()

		await page.goto(first.url)
		await provedBy(page, "Email della banca")
	})

	await test.step("connect the account at the bank", async () => {
		const consent = async () => {
			await page.goto(`/payout-methods/${owner.accountId}`)
			await page
				.getByLabel("La tua banca")
				.selectOption("Banca di Prova")
			await page
				.getByRole("button", { name: "Collega il conto" })
				.click()
		}

		bank.consents = false
		await consent()
		await expect(
			page.getByText("Collegamento annullato in banca."),
		).toBeVisible()
		expect(page.url()).toContain(owner.accountId)

		bank.consents = true
		await consent()
		await expect(page.getByText("Conto collegato.")).toBeVisible()
	})

	await test.step("the ledger confirms the emailed transfer, and pays nothing else", async () => {
		bank.credits.push({
			id: "E1",
			amount: "25.00",
			text: "saldo",
		})
		await worker("bank-sync")
		await page.goto(first.url)
		await provedBy(page, "Movimenti del conto")
		await page.goto(second.url)
		await expect(
			page.getByText("In attesa", { exact: true }).first(),
		).toBeVisible()
	})

	await test.step("a second credit pays the second request", async () => {
		bank.credits.push({
			id: "E2",
			amount: "25.00",
			text: "saldo",
		})
		await worker("bank-sync")
		await page.goto(second.url)
		await provedBy(page, "Movimenti del conto")
	})

	bank.server.close()
})
