/**
 * Mirrors the contracts in src/StoCash.Api/Contracts.
 *
 * Hand-written rather than generated: the surface is small, and a type that
 * drifts from the API fails loudly at the one place that parses the response
 * instead of silently somewhere deep in a page.
 */

export type PaymentStatus =
	"Pending" | "Paid" | "Failed" | "Expired" | "NeedsReview"

export type SettlementEvidence = "Email" | "Bank" | "Manual"

export type Payment = {
	id: string
	token: string
	amount: number
	currency: string
	expectedPayerIban: string | null
	status: PaymentStatus
	createdAt: string
	expiresAt: string
	paidAt: string | null
	/** What proved the settlement; null until Paid, and for payments settled before it was recorded. */
	evidence: SettlementEvidence | null
	callbackUrl: string | null
	callbackNotifiedAt: string | null
	payoutAccountId: string | null
	/** The owner's own label for who owes this. Never shown to the payer. */
	payerName: string | null
	/** What the payment is for, in the owner's words. Shown to the payer. */
	description: string | null
	/** ISO date (yyyy-mm-dd). */
	dueDate: string | null
	payerEmail: string | null
	remindersEnabled: boolean
	scheduleId: string | null
}

export type CreatePaymentInput = {
	amount: number
	currency: string
	expectedPayerIban?: string | null
	callbackUrl?: string | null
	payoutAccountId?: string | null
	payerName?: string | null
	description?: string | null
	dueDate?: string | null
	payerEmail?: string | null
	reminders?: boolean
}

export type User = {
	id: string
	email: string
	displayName: string | null
	emailVerified: boolean
	canSignInWithPassword: boolean
	/** Inherited by new payments that do not carry their own. */
	defaultCallbackUrl: string | null
}

export type SignInResponse = {
	token: string
	user: User
}

export type EmailConnectionState =
	"Pending" | "Connected" | "Disconnected"

export type FilterFormat = "Gmail" | "Sieve" | "Manual"

/**
 * One mailbox a user has connected, and the ingest address StoCash derived for
 * it. The address is per mailbox rather than per bank on purpose: every Gmail
 * forwarding destination costs a full Google verification round trip.
 */
export type ConnectedMailbox = {
	id: string
	address: string
	provider: FilterFormat
	/** Forwarding through the owner's filter, or read directly with an app password. */
	method: "Forwarding" | "Direct"
	/**
	 * Where this mailbox's filter must forward to. Null for a direct (Gmail
	 * API) connection, which forwards nothing.
	 */
	ingestAddress: string | null
	state: EmailConnectionState
	/**
	 * The code Google mailed to the ingest address, once it has arrived. Gmail
	 * forwards nothing to a destination until this has been pasted back into
	 * its settings, so showing it is what unblocks onboarding.
	 */
	forwardingConfirmationCode: string | null
	forwardingConfirmationUrl: string | null
	/**
	 * The confirmation has not arrived in far longer than Google takes —
	 * usually a Workspace tenant that forbids external forwarding, where
	 * nothing ever fails visibly.
	 */
	forwardingBlocked: boolean
	createdAt: string
	verifiedAt: string | null
	/**
	 * The words the owner's own filter looks for, which every probe carries.
	 * Empty when the filter matches the [StoCash-Verify] marker instead.
	 */
	probeKeywords: string[]
}

export type NotificationSource = {
	id: string
	connectedMailboxId: string
	displayName: string
	senderPattern: string
	contentKeywords: string[]
	filterFormat: FilterFormat
	state: EmailConnectionState
	amountLabel: string | null
	ibanLabel: string | null
	debtorLabel: string | null
	createdAt: string
	verifiedAt: string | null
	/**
	 * When the bank's own mail first came through. The probe proves the
	 * forwarding and the filter's marker; only this proves the filter catches
	 * the bank's sender too.
	 */
	firstNotificationAt: string | null
}

export type ExtractionTemplate = {
	id: string
	notificationSourceId: string
	name: string
	bodyText: string
	createdAt: string
}

export type ApiKey = {
	id: string
	name: string
	keyPreview: string
	scopes: string[]
	createdAt: string
	expiresAt: string | null
	lastUsedAt: string | null
	revokedAt: string | null
	/** A test-mode key (sk_test_…): test payments only. */
	test: boolean
}

/** The create call is the only response that ever carries the secret. */
export type IssuedApiKey = {
	key: ApiKey
	secret: string
}

/** What ingestion made of a message that reached an ingest address. */
export type InboxEntryKind =
	| "ProviderMessage"
	| "VerificationProbe"
	| "Notification"
	| "Unreadable"

/**
 * One message in the owner's sto.cash inbox. Only a provider message carries
 * a body, and it is untrusted plain text: render it as text, never as links.
 */
export type InboxEntry = {
	id: string
	connectedMailboxId: string
	from: string
	subject: string | null
	receivedAt: string
	kind: InboxEntryKind
	/** For a notification, the reconciliation outcome's name. */
	outcome: string | null
	paymentId: string | null
	/** The bank whose sender this matched; null for a sender never configured. */
	notificationSourceId: string | null
	body: string | null
}

/** A bank account read as evidence; the session behind it never leaves the server. */
export type BankConnection = {
	id: string
	institution: string
	country: string
	iban: string | null
	accountName: string | null
	currency: string
	connected: boolean
	connectedAt: string
	validUntil: string
	lastSyncedAt: string | null
	disconnectedAt: string | null
	disconnectReason:
		"Owner" | "ConsentExpired" | "ConsentRevoked" | null
}

export type BankInstitution = {
	name: string
	country: string
	maxConsentDays: number | null
}
