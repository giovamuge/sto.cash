import { execFile } from "node:child_process"
import { promisify } from "node:util"

import {
	expect,
	type APIRequestContext,
	type Page,
} from "@playwright/test"

const API = process.env.LIVE_API_URL!
export const IBAN = "IT60X0542811101000000123456"
const SENDER = "avvisi@bancadiprova.example"

/** One of the worker's jobs, run once as the timer would. */
export const worker = (job: "bank-sync" | "collect") =>
	// Not the synchronous call: the pretend bank answers from this process.
	promisify(execFile)("dotnet", [process.env.LIVE_WORKER!, job], {
		cwd: process.env.LIVE_DIR,
		timeout: 30_000,
		env: {
			...process.env,
			Email__Smtp__Enabled: "true",
			Email__Smtp__Host: "127.0.0.1",
			Email__Smtp__Port: process.env.LIVE_MAIL_PORT,
			Email__Smtp__UseSsl: "false",
			Email__Smtp__Username: "live",
			Email__Smtp__Password: "live",
			Email__Smtp__FromAddress: "live@example.com",
		},
	})

/**
 * Someone who signed up in the browser and has one account, watched through
 * the bank's emails: where every journey starts.
 */
export async function signUp(
	page: Page,
	api: APIRequestContext,
	name: string,
) {
	await page.goto("/signup")
	await page.getByLabel("Nome e cognome").fill(name)
	await page
		.getByLabel("Email")
		.fill(`live-${Date.now()}@example.com`)
	await page
		.getByLabel("Password", { exact: true })
		.fill("una password lunga")
	await page.getByRole("button", { name: "Crea account" }).click()
	await page.waitForURL("**/verify-email")

	const session = (await page.context().cookies()).find(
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

	await page.goto("/payout-methods/new")
	await page.getByLabel("Intestatario").fill(name)
	await page.getByLabel("IBAN", { exact: true }).fill(IBAN)
	await page.getByRole("button", { name: "Aggiungi conto" }).click()
	await page.waitForURL("**/payout-methods")

	const [account] = await call("GET", "/payout-accounts")
	const mailbox = await call("POST", "/connected-mailboxes", {
		address: "titolare@gmail.com",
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

	return {
		call,
		accountId: account.id as string,
		/** The bank writes, and the owner's filter forwards it. */
		bankWrites: (subject: string, body: string) =>
			call("POST", "/dev/email/simulate", {
				from: SENDER,
				subject,
				body,
				deliveredTo: mailbox.ingestAddress,
			}),
	}
}
