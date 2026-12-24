import { execFile } from "node:child_process"
import { promisify } from "node:util"

import { expect, test, type Page } from "@playwright/test"

import { startFakeBank } from "./fake-bank"

const API = process.env.LIVE_API_URL!
const IBAN = "IT60X0542811101000000123456"
const SENDER = "avvisi@bancadiprova.example"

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
	context,
	browser,
	request: api,
}) => {
	test.setTimeout(120_000)
	const bank = startFakeBank(IBAN)
	// Not the synchronous call: the pretend bank answers from this process.
	const worker = () =>
		promisify(execFile)(
			"dotnet",
			[process.env.LIVE_WORKER!, "bank-sync"],
			{ cwd: process.env.LIVE_DIR, timeout: 30_000 },
		)

	await test.step("sign up", async () => {
		await page.goto("/signup")
		await page.getByLabel("Nome e cognome").fill("Giulia Prova")
		await page
			.getByLabel("Email")
			.fill(`live-${Date.now()}@example.com`)
		await page
			.getByLabel("Password", { exact: true })
			.fill("una password lunga")
		await page
			.getByRole("button", { name: "Crea account" })
			.click()
		await page.waitForURL("**/verify-email")
	})

	const session = (await context.cookies()).find(
		(cookie) => cookie.name === "stocash_session",
	)!.value
	const call = async (
		method: string,
		path: string,
		data?: unknown,
	) => {
		const response = await api.fetch(`${API}${path}`, {
			method,
			data,
			headers: { Authorization: `Bearer ${session}` },
		})
		expect(response.ok(), `${method} ${path}`).toBe(true)
		return response.json().catch(() => null)
	}
	await call("POST", "/dev/auth/me/verify-email")
	await call("POST", "/dev/me/plan/pro")

	await test.step("add the account", async () => {
		await page.goto("/payout-methods/new")
		await page.getByLabel("Intestatario").fill("Giulia Prova")
		await page.getByLabel("IBAN", { exact: true }).fill(IBAN)
		await page
			.getByRole("button", { name: "Aggiungi conto" })
			.click()
		await page.waitForURL("**/payout-methods")
	})

	const [account] = await call("GET", "/payout-accounts")
	const mailbox = await call("POST", "/connected-mailboxes", {
		address: "giulia@gmail.com",
		provider: "Gmail",
	})
	await call("PUT", `/payout-accounts/${account.id}/detection`, {
		connectedMailboxId: mailbox.id,
		displayName: "Banca di Prova",
		senderPattern: SENDER,
	})
	await call(
		"POST",
		`/connected-mailboxes/${mailbox.id}/send-probe`,
	)

	const first = await request(page, "25")
	const second = await request(page, "25")

	await test.step("the payer sees the transfer arrive", async () => {
		const payer = await (await browser.newContext()).newPage()
		await payer.clock.install()
		await payer.goto(`/pay/${first.token}`)
		await expect(payer.getByText("In attesa")).toBeVisible()

		await call("POST", "/dev/email/simulate", {
			from: SENDER,
			subject: "Bonifico in entrata",
			body: `Hai ricevuto un bonifico di 25,00 EUR da Mario Rossi.\nCausale: ${first.token}`,
			deliveredTo: mailbox.ingestAddress,
		})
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
			await page.goto(`/payout-methods/${account.id}`)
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
		expect(page.url()).toContain(account.id)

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
		await worker()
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
		await worker()
		await page.goto(second.url)
		await provedBy(page, "Movimenti del conto")
	})

	bank.server.close()
})
