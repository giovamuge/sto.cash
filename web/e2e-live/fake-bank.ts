import { createServer, type Server } from "node:http"

type Credit = { id: string; amount: string; text: string }

/**
 * Enable Banking as the API and the worker see it, with one bank. `consents`
 * is what the owner answers there; `credits` what the next read returns.
 */
export function startFakeBank(iban: string): {
	credits: Credit[]
	consents: boolean
	server: Server
} {
	const origin = `http://127.0.0.1:${process.env.LIVE_BANK_PORT}`
	const bank = { credits: [] as Credit[], consents: true }
	const server = createServer(async (request, response) => {
		let body = ""
		for await (const chunk of request) {
			body += chunk
		}
		const json = (value: unknown) => {
			response.setHeader("content-type", "application/json")
			response.end(JSON.stringify(value))
		}
		const path = new URL(request.url ?? "/", origin).pathname

		if (path === "/aspsps") {
			return json({
				aspsps: [{ name: "Banca di Prova", country: "IT" }],
			})
		}
		if (path === "/auth") {
			const { state, redirect_url } = JSON.parse(body)
			// A page of its own, as a bank has: a consent on the console's
			// origin would be prefetched by Next, spending the state.
			const consent = new URL("/consent", origin)
			consent.searchParams.set("to", redirect_url)
			consent.searchParams.set("state", state)
			return json({ url: consent.href })
		}
		if (path === "/consent") {
			const query = new URL(request.url!, origin).searchParams
			const back = new URL(query.get("to")!)
			back.searchParams.set(
				bank.consents ? "code" : "error",
				bank.consents ? "ok" : "access_denied",
			)
			back.searchParams.set("state", query.get("state")!)
			response.writeHead(302, { location: back.href })
			return response.end()
		}
		if (path === "/sessions") {
			const validUntil = new Date(Date.now() + 90 * 86_400_000)
			return json({
				session_id: "session",
				accounts: [
					{
						uid: "account",
						account_id: { iban },
						name: "Conto",
						currency: "EUR",
					},
				],
				access: { valid_until: validUntil.toISOString() },
				aspsp: { name: "Banca di Prova", country: "IT" },
			})
		}
		if (path === "/accounts/account/transactions") {
			return json({
				transactions: bank.credits.map((credit) => ({
					entry_reference: credit.id,
					status: "BOOK",
					credit_debit_indicator: "CRDT",
					booking_date: new Date()
						.toISOString()
						.slice(0, 10),
					transaction_amount: {
						amount: credit.amount,
						currency: "EUR",
					},
					remittance_information: [credit.text],
				})),
			})
		}
		response.statusCode = 404
		response.end()
	})
	server.listen(Number(process.env.LIVE_BANK_PORT), "127.0.0.1")
	return Object.assign(bank, { server })
}
