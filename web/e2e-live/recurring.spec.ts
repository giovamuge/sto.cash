import { expect, test } from "@playwright/test"

import { startFakeMail } from "./fake-mail"
import { signUp, worker } from "./owner"

const TENANT = "inquilino@example.com"

/** What repeats on its own: the instalments, and the mail about them. */
test("a recurring request is issued, asked for and paid", async ({
	page,
	request: api,
}) => {
	test.setTimeout(120_000)
	const post = startFakeMail()
	const owner = await signUp(page, api, "Marta Prova")

	let instalment = ""
	await test.step("a recurring request is issued, paused and resumed", async () => {
		await page.goto("/payments/new")
		await page.getByLabel("Importo").fill("12")
		await page.getByText("Ogni mese").click()
		await page
			.getByLabel("Primo pagamento il")
			.fill(
				new Date(Date.now() + 86_400_000)
					.toISOString()
					.slice(0, 10),
			)
		await page.getByLabel("Quante volte").fill("3")
		await page.getByText("Altre opzioni").click()
		await page.getByLabel("Email di chi paga").fill(TENANT)
		await page
			.getByLabel("Manda richiesta e promemoria per email")
			.check()
		await page
			.getByRole("button", {
				name: "Crea richiesta ricorrente",
			})
			.click()
		await page.waitForURL(/\/payments\/recurring\/[0-9a-f-]{36}/)
		await expect(page.getByText("1 di 3")).toBeVisible()

		const link = page.getByText(/^PAY-?[0-9A-Z]{8}$/).first()
		instalment = (await link.innerText()).replace("-", "")
		await page
			.getByRole("button", { name: "Metti in pausa" })
			.click()
		await expect(page.getByText("In pausa")).toBeVisible()
		await page.getByRole("button", { name: "Riprendi" }).click()
		await expect(
			page.getByRole("button", { name: "Metti in pausa" }),
		).toBeVisible()
	})

	await test.step("each is written to once", async () => {
		const received = () =>
			post.mails.filter((mail) => mail.to === TENANT)

		await worker("collect")
		await worker("collect")
		expect(received()).toHaveLength(1)
		expect(received()[0]!.text).toContain(`/pay/${instalment}`)

		await owner.bankWrites(
			"Bonifico in entrata",
			`Hai ricevuto un bonifico di 12,00 EUR da Luca Blu.\nCausale: ${instalment}`,
		)
		await worker("collect")
		await worker("collect")
		// The owner hears at once; the payer, already written to today, gets
		// the receipt tomorrow.
		expect(
			post.mails.filter((mail) =>
				mail.text.includes("Lo abbiamo riconosciuto"),
			),
		).toHaveLength(1)
		expect(received()).toHaveLength(1)
	})

	post.server.close()
})
