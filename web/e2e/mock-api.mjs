// A fixed stand-in for the StoCash API, so screenshots depend on neither .NET,
// a database, random tokens nor the time of day. Timestamps are relative to
// FIXED_NOW, which fixed-clock.js also pins the Next server to.
import { createServer } from "node:http"

const now = Date.parse(
	process.env.FIXED_NOW ?? "2026-10-20T10:00:00Z",
)
const at = (hours) => new Date(now + hours * 3_600_000).toISOString()

const user = {
	id: "u1",
	email: "giulia@example.com",
	displayName: "Giulia Rossi",
	emailVerified: true,
	canSignInWithPassword: true,
	defaultCallbackUrl: null,
}

const account = {
	id: "a1",
	displayName: "Conto Intesa",
	iban: "IT60X0542811101000000123456",
	holderName: "Giulia Rossi",
	bic: null,
	payPalHandle: "giuliarossi",
	satispayHandle: null,
	revolutHandle: "giuliar",
	isDefault: true,
	supportsSepaQr: true,
	notificationSourceId: "s1",
	createdAt: at(-720),
}

// A second account at another bank, watched on the same email.
const finecoAccount = {
	...account,
	id: "a2",
	displayName: "Conto Fineco",
	iban: "IT02A0301503200000003517230",
	payPalHandle: null,
	revolutHandle: null,
	isDefault: false,
	notificationSourceId: "s2",
	createdAt: at(-710),
}

const payment = (id, token, amount, status, extra = {}) => ({
	id,
	token,
	amount,
	currency: "EUR",
	expectedPayerIban: null,
	status,
	createdAt: at(-2),
	expiresAt: at(718),
	paidAt: status === "Paid" ? at(-1) : null,
	evidence: status === "Paid" ? "Email" : null,
	callbackUrl: null,
	callbackNotifiedAt: null,
	payoutAccountId: "a1",
	payerName: "Marco Bianchi",
	description: null,
	dueDate: null,
	payerEmail: null,
	remindersEnabled: false,
	scheduleId: null,
	...extra,
})

const payments = [
	payment("p1", "PAYX7K29Q4M", 45, "Pending", {
		description: "Cena di sabato",
		dueDate: at(120),
	}),
	payment("p2", "PAYB3N8R2TZ", 120.5, "NeedsReview", {
		payerName: "Luca Verdi",
		description: "Affitto garage",
	}),
	payment("p3", "PAYQ9W4E7LC", 18, "Paid", {
		description: "Regalo Anna",
	}),
	payment("p4", "PAYM2H6J8DK", 1250, "Expired", {
		payerName: null,
	}),
]

const mailbox = {
	id: "m1",
	address: "giulia@gmail.com",
	provider: "Gmail",
	method: "Forwarding",
	ingestAddress: "v1abcdefgh234567@in.sto.cash",
	state: "Connected",
	forwardingConfirmationCode: null,
	forwardingConfirmationUrl: null,
	forwardingBlocked: false,
	probeKeywords: ["bonifico in ingresso"],
	createdAt: at(-700),
	verifiedAt: at(-699),
}

// Half way through the setup: Google's confirmation has arrived — a link and no
// code, as Google sends it today — and the sto.cash inbox shows it next to what
// came through afterwards.
const pendingMailbox = {
	...mailbox,
	id: "m2",
	state: "Pending",
	forwardingConfirmationCode: null,
	forwardingConfirmationUrl:
		"https://mail-settings.google.com/mail/vf-ANGjdJ8-example",
	verifiedAt: null,
}

const inbox = [
	{
		id: "i3",
		connectedMailboxId: "m1",
		from: "notifiche@intesasanpaolo.com",
		subject: "Bonifico in entrata",
		receivedAt: at(-2),
		kind: "Notification",
		outcome: "Matched",
		paymentId: "p3",
		notificationSourceId: "s1",
		body: null,
	},
	{
		id: "i2",
		connectedMailboxId: "m1",
		from: "notifiche@intesasanpaolo.com",
		subject: "Il tuo estratto conto è disponibile",
		receivedAt: at(-30),
		kind: "Unreadable",
		outcome: null,
		paymentId: null,
		notificationSourceId: "s1",
		body: null,
	},
	// A filter catching mail no linked bank sends: flagged in the inbox.
	{
		id: "i4",
		connectedMailboxId: "m1",
		from: "offerte@negozio.example",
		subject: "Saldi di fine stagione",
		receivedAt: at(-40),
		kind: "Unreadable",
		outcome: null,
		paymentId: null,
		notificationSourceId: null,
		body: null,
	},
	{
		id: "i1",
		connectedMailboxId: "m2",
		from: "forwarding-noreply@google.com",
		subject:
			"(Conferma inoltro Gmail - Posta ricevuta da giulia@gmail.com)",
		receivedAt: at(-45),
		kind: "ProviderMessage",
		outcome: null,
		paymentId: null,
		notificationSourceId: null,
		body: "giulia@gmail.com ha richiesto l'inoltro automatico della posta al tuo indirizzo.\n\nFai clic sul link di seguito per confermare la richiesta:\n\nhttps://mail-settings.google.com/mail/vf-ANGjdJ8-example",
	},
]

const source = (
	id,
	mailboxId,
	displayName,
	senderPattern,
	extra,
) => ({
	id,
	connectedMailboxId: mailboxId,
	displayName,
	senderPattern,
	contentKeywords: [],
	filterFormat: "Gmail",
	state: "Connected",
	amountLabel: null,
	ibanLabel: null,
	debtorLabel: null,
	createdAt: at(-700),
	verifiedAt: at(-699),
	firstNotificationAt: null,
	...extra,
})

// One bank already receiving, one connected and still waiting for its first
// real notification, and one left on the half-set-up email by no account.
const sources = [
	source("s1", "m1", "Intesa Sanpaolo", "@intesasanpaolo.com", {
		firstNotificationAt: at(-600),
	}),
	source("s2", "m1", "FinecoBank", "@finecobank.com"),
	source("s3", "m2", "UniCredit", "@unicredit.it", {
		state: "Pending",
		verifiedAt: null,
	}),
]

const profile = {
	slug: "giulia",
	displayName: "Giulia Rossi",
	message: "Grazie!",
	payoutAccountIds: ["a1"],
	isPublished: true,
	requiresPasscode: false,
	updatedAt: at(-48),
	hasAvatar: false,
}

const apiKeys = [
	{
		id: "k1",
		name: "Contabilità",
		keyPreview: "sk_live_4f2a",
		scopes: ["payments"],
		createdAt: at(-240),
		expiresAt: null,
		lastUsedAt: at(-3),
		revokedAt: null,
	},
]

const paymentsByStatus = Object.fromEntries(
	["Pending", "Paid", "Failed", "Expired", "NeedsReview"].map(
		(status) => [
			status,
			payments.filter((p) => p.status === status).length,
		],
	),
)

const routes = {
	"GET /me/summary": {
		payments: payments.length,
		paymentsByStatus,
		needingReview: paymentsByStatus.NeedsReview,
		payoutAccounts: 2,
		connectedMailboxes: 2,
		toCollect: [
			{
				currency: "EUR",
				amount: 120,
				count: paymentsByStatus.Pending,
			},
		],
		collected: [
			{
				currency: "EUR",
				amount: 45,
				count: paymentsByStatus.Paid,
			},
		],
		collectedSince: at(-720),
	},
	"GET /me/plan": {
		plan: "pro",
		proUntil: at(24 * 200),
		limits: {
			mailboxes: 3,
			paymentsPerMonth: null,
			bankFeed: true,
		},
		usage: { mailboxes: 2, paymentsThisMonth: payments.length },
		upgradeUrl: "https://sto.cash/stocash/pro",
	},
	"GET /connected-mailboxes/inbox": inbox,
	"GET /connected-mailboxes/m1": mailbox,
	"GET /connected-mailboxes/m1/inbox": inbox,
	"GET /connected-mailboxes/m2": pendingMailbox,
	"GET /connected-mailboxes/m2/inbox": inbox,
	"GET /auth/me": user,
	"GET /profile": profile,
	"GET /profile/slug-availability": {
		slug: profile.slug,
		available: true,
		reason: "Yours",
	},
	"GET /api-keys": apiKeys,
	"GET /u/giulia": {
		slug: profile.slug,
		displayName: profile.displayName,
		message: profile.message,
		methods: [
			{
				iban: account.iban,
				holderName: account.holderName,
				bic: null,
				payPalHandle: account.payPalHandle,
				satispayHandle: null,
				revolutHandle: account.revolutHandle,
			},
		],
		hasAvatar: false,
	},
	"GET /auth/providers": ["Google"],
	"GET /ingestion/status": {
		lastIngestedAt: at(-0.2),
		deploymentMode: "Cloud",
	},
	"GET /payout-accounts": [account, finecoAccount],
	"GET /notification-sources": sources,
	"GET /notification-sources/s1/templates": [],
	"GET /connected-mailboxes/m1/filter":
		"<?xml version='1.0' encoding='UTF-8'?><feed/>",
	"GET /connected-mailboxes": [mailbox, pendingMailbox],
	"GET /bank-connections": [],
	"GET /bank-connections/institutions": [
		{
			name: "Intesa Sanpaolo",
			country: "IT",
			maxConsentDays: 180,
		},
		{ name: "UniCredit", country: "IT", maxConsentDays: 90 },
	],
	"GET /schedules": [],
	"GET /payments/p1": payments[0],
	"GET /payments/p1/activity": [
		{ kind: "Opened", method: null, occurredAt: at(-1.5) },
	],
	"GET /payments/p1/notices": [],
	"GET /payments/p2": payments[1],
	"GET /payments/p2/activity": [],
	"GET /payments/p2/notices": [],
	"GET /pay/PAYX7K29Q4M": {
		token: "PAYX7K29Q4M",
		amount: 45,
		currency: "EUR",
		status: "Pending",
		expiresAt: at(718),
		description: "Cena di sabato",
		dueDate: at(120),
		payee: {
			iban: account.iban,
			holderName: account.holderName,
			bic: null,
			payPalHandle: account.payPalHandle,
			satispayHandle: null,
			revolutHandle: account.revolutHandle,
		},
	},
	"GET /pay/PAYCHECKOUT2": {
		token: "PAYCHECKOUT2",
		amount: 45,
		currency: "EUR",
		status: "Pending",
		expiresAt: at(718),
		description: "Cena di sabato",
		dueDate: at(120),
		payee: {
			iban: account.iban,
			holderName: account.holderName,
			bic: null,
			payPalHandle: account.payPalHandle,
			satispayHandle: null,
			revolutHandle: account.revolutHandle,
		},
		returnUrl: "https://shop.example/cart",
	},
	"GET /pay/PAYCHECKOUT3": {
		token: "PAYCHECKOUT3",
		amount: 45,
		currency: "EUR",
		status: "Paid",
		expiresAt: at(718),
		description: "Cena di sabato",
		dueDate: at(120),
		payee: {
			iban: account.iban,
			holderName: account.holderName,
			bic: null,
			payPalHandle: account.payPalHandle,
			satispayHandle: null,
			revolutHandle: account.revolutHandle,
		},
		returnUrl: "https://shop.example/thanks",
	},
}

const paymentCode = {
	id: "c1",
	code: "CORSO25",
	title: "Corso di ceramica, 4 lezioni",
	amount: 120,
	currency: "EUR",
	payoutAccountId: null,
	maxQuantity: 2,
	validUntil: null,
	maxPayments: 20,
	issuedCount: 7,
	isActive: true,
	availability: "Available",
	createdAt: at(-240),
	updatedAt: at(-240),
}
routes["GET /payment-codes"] = [
	paymentCode,
	{
		...paymentCode,
		id: "c2",
		code: "QUOTA2026",
		title: "Quota associativa 2026",
		amount: 30,
		maxQuantity: 1,
		maxPayments: null,
		issuedCount: 0,
		isActive: false,
		availability: "Inactive",
	},
]
routes["GET /payment-codes/c1"] = paymentCode
routes["GET /u/giulia/codes/CORSO25"] = {
	displayName: profile.displayName,
	code: paymentCode.code,
	title: paymentCode.title,
	amount: paymentCode.amount,
	currency: paymentCode.currency,
	maxQuantity: paymentCode.maxQuantity,
	availability: "Available",
}

// Paths the API fails on, so the error boundary has something to catch.
const failing = new Set(["/payments/p-broken"])

// An owner part way through setting up (the home screen's checklist): the
// second account is watched by no bank and there is no personal link yet.
const SETUP_TOKEN = "st_e2e_setup"

function respond(method, path, query, token) {
	if (token === SETUP_TOKEN && method === "GET") {
		if (path === "/payout-accounts") {
			return [
				account,
				{ ...finecoAccount, notificationSourceId: null },
			]
		}
		if (path === "/profile") {
			return undefined
		}
	}
	if (method === "GET" && path === "/payments") {
		const status = query.get("status")
		return status
			? payments.filter((p) => p.status === status)
			: payments
	}
	if (method !== "GET") {
		return null
	}
	return routes[`${method} ${path}`]
}

createServer((request, response) => {
	const url = new URL(request.url, "http://mock")
	if (failing.has(url.pathname)) {
		response.writeHead(500).end()
		return
	}
	const body = respond(
		request.method,
		url.pathname,
		url.searchParams,
		request.headers.authorization?.replace(/^Bearer /, ""),
	)

	if (body === undefined) {
		console.error(
			`mock-api: no fixture for ${request.method} ${url.pathname}`,
		)
		response.writeHead(404).end()
		return
	}
	if (body === null) {
		response.writeHead(204).end()
		return
	}
	response
		.writeHead(200, { "Content-Type": "application/json" })
		.end(JSON.stringify(body))
}).listen(Number(process.env.MOCK_API_PORT ?? 4517), "127.0.0.1")
