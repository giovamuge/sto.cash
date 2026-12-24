# API

For whoever integrates sto.cash: credentials, routes, callbacks and the payer's page.

## Authentication

Three ways in, one verification path.

**Sessions.** `POST /auth/sign-in` returns an opaque token (`st_…`) to send as
`Authorization: Bearer`. Expiry slides on use within an absolute ceiling.
Revocation takes effect on the next request.

**API keys.** For scripts and third-party services: `POST /api-keys` returns a
secret (`sk_…`) **once**, scoped and optionally expiring, used as a bearer
token exactly like a session. This is the Stripe/GitHub model, with the same
guardrails — scannable prefix, scopes, last-used tracking, instant revocation.
A scope is `{area}:read` or `{area}:write` for `payments` (requests and
recurring ones), `accounts`, `mailboxes` and `profile`; write does not imply
read, an unknown scope is refused, and a key with none is unrestricted. No key
can manage keys or rotate the webhook secret: that takes the owner's session.

**Google, GitHub and Apple.** Authorization-code (+ PKCE where the provider
supports it), written directly rather than via the framework handlers. An external identity may open a new account freely,
but may only claim an account that already holds its email address when the
provider states that address is verified.

No JWTs anywhere. Every credential is a random opaque string, stored only as a
SHA-256 digest — a copy of the database grants nobody a working session. Sign-in
takes the same time for an unknown address as for a real one, so response
timing cannot be used to enumerate accounts.

**Email verification.** Password sign-ups receive a single-use link; signing in
through a provider that already verified the address skips it.

## API

| | |
|---|---|
| `POST /auth/register` · `/sign-in` · `/sign-out` · `/sign-out-everywhere` | Accounts and sessions |
| `GET /auth/me` · `/verify-email` · `POST /auth/resend-verification` | |
| `POST /auth/forgot-password` · `/reset-password` | A reset link to the account's own address (always 202, valid one hour, single use); choosing the new password ends every session and API key |
| `GET /me/plan` | The caller's Cloud plan (`free` or `pro`, null when self-hosted), its limits and what counts against them this month, and where to pay for Pro (`upgradeUrl`, from `Plans:UpgradeUrl`). Anything a plan does not include is refused with 403 `plan_limit` (a session only) |
| `GET /me/summary` | The caller's counts — payments in total and by status, those needing review, payout accounts, connected mailboxes — so a client does not download lists to count them (a session only, not an API key) |
| `GET /auth/providers` · `/auth/{provider}/start` · `/callback` | External sign-in |
| `POST /auth/app/exchange` | The phone app collects its external sign-in |
| `POST /api-keys` · `GET /api-keys` · `POST /api-keys/{id}/revoke` | API keys |
| `GET /webhooks/secret` · `POST /webhooks/secret/rotate` | Callback signing key |
| `POST /payments` · `GET /payments` · `/payments/{id}` | Payments, newest first (accepts `description`, `callbackUrl`, `reference`, `metadata`, [`successUrl` and `cancelUrl`](#hosted-checkout) and an [`Idempotency-Key`](#idempotency); [paged](#paging)) |
| `POST /payments/{id}/confirm-paid` · `/dismiss-review` | Manual review |
| `POST /connected-mailboxes` · `GET` · `/{id}` · `DELETE /{id}` | Mailboxes, and their ingest addresses; removing a forwarding one takes its banks and inbox (409 for a direct one: disconnect it) |
| `GET /connected-mailboxes/{id}/filter` | Optional ready-made rule for every bank on the mailbox (409 with no bank yet) |
| `PUT /connected-mailboxes/{id}/probe-keywords` · `POST /connected-mailboxes/{id}/send-probe` | The words the owner's filter looks for; "my filter is in place" (rate limited) |
| `GET /connected-mailboxes/{id}/inbox` | What reached the address and what became of it, newest first ([paged](#paging); the newest 50 without paging); only a provider message keeps its body (7 days); entries last 30 days |
| `POST /notification-sources` · `GET` · `/{id}` · `/{id}/filter` · `DELETE /{id}` | Bank senders behind detection (idempotent per mailbox and sender) |
| `POST /notification-sources/{id}/templates` · `GET` · `DELETE` | Extraction templates |
| `POST /payout-accounts` · `GET` · `PUT /{id}` · `/{id}/default` · `DELETE /{id}` | Where money arrives |
| `PUT /payout-accounts/{id}/detection` · `DELETE` | Automatic detection for the account, from its bank's mail to one mailbox |
| `GET /payout-accounts/{id}/wallet-pass` · `GET /wallet/status` | The account as an Apple Wallet pass (501 without a Pass Type ID certificate) |
| `GET /payments/{id}/activity` | What happened on the payment's link, newest first ([paged](#paging)) |
| `POST /payments/{id}/mark-paid` · `GET /payments/{id}/notices` | Settle by hand; the emails a payment caused |
| `POST /schedules` · `GET` · `/{id}` · `/{id}/payments` · `POST /{id}/pause` · `/resume` · `/end` | Recurring requests, newest first; the list and a schedule's instalments are [paged](#paging) |
| `POST /payment-codes` · `GET` · `/{id}` · `PUT /{id}` | Payment codes: one price per kind of order, switched off rather than deleted ([paged](#paging)) |
| `GET /profile` · `PUT /profile` · `PUT /profile/passcode` · `GET /profile/slug-availability` | The owner's public link |
| `GET /profile/avatar` · `PUT` · `DELETE` | The profile photo: a JPEG or PNG body, at most 512 KB (413 beyond) |
| `GET /u/{slug}` · `/u/{slug}/avatar` · `POST /u/{slug}/unlock` | **Public** — the profile page, its photo, and its optional security code |
| `GET /u/{slug}/codes/{code}` · `POST /u/{slug}/codes/{code}/payments` | **Public** — a payment code's price, and a payment of it for a visitor (rate limited) |
| `GET /pay/{token}` · `POST /pay/{token}/events` | **Public** — the payer's view and their activity, rate limited; a payment keeps at most 100 events |
| `POST /inbound/email` | **Relay only** — raw MIME pushed by the Cloudflare Email Worker, HMAC-signed |
| `POST /dev/email/simulate` · `/dev/email/send-test` | **Development only** |

Everything except sign-up, sign-in, the OAuth entry points, the payer view and
the relay route requires a bearer credential, and every response is scoped to
the calling account. The relay route authenticates the relay instead: an
HMAC (`Ingest__RelaySecret`) over the envelope recipient and every byte of the
message, checked before anything reads the body. It is disabled while that
secret is blank.

`GET /pay/{token}` is the one route an anonymous caller can read from. It
returns a hand-built minimal projection — amount, currency, status, expiry, and
the description the owner wrote for the payer — and never the owner's fields, so a field added to the payment cannot leak into
it by default. It is rate limited because a token is 40 bits: enough that
enumeration is impractical, but only while the request rate is capped.

A payment code link (`sto.cash/{slug}/{code}`) is the no-code way to ask for
payments from a form, a ticketing page or a poster. The code holds the amount,
the currency and the payout account; the link carries only labels —
`?ref=` (the integrator's own id), `name`, `email`, `qty` — so editing a URL
never changes what is owed. `POST /u/{slug}/codes/{code}/payments` takes those
labels and answers with the token of a new payer page, or of the one the same
`reference` already has. Nothing is written until the visitor asks, a code
keeps at most 200 unpaid payments, and the address a visitor types is never
written to. A profile's security code does not apply to its code links. Design
and limits: [docs/PRODUCT.md](PRODUCT.md) §5.

### Paging

The lists that grow — payments, a payment's activity, a mailbox's inbox,
schedules, a schedule's instalments and payment codes — are read a page at a time, in the
database:

| | |
|---|---|
| `?limit=` | Rows in the page, 1–200 (100 when only a cursor is given) |
| `?cursor=` | Where to continue, exactly as the previous page returned it |
| `X-Next-Cursor` | Response header: the cursor of the following page, absent on the last |

The body is still a plain JSON array, and a request with neither parameter gets
the whole list as before (the inbox: its newest 50). A cursor is opaque — a
position, not an offset — so rows created while a client reads are never
skipped or repeated; one the API never issued is a `400`. `?offset=` remains on
`/payments` and `/schedules` for clients that page by position, and gives way
to a cursor.

### Idempotency

Send an `Idempotency-Key` header with `POST /payments` (any string up to 255
characters, unique per request you mean to make — an order id works) and a
retry can never create a second payment: the same key with the same body
returns the first payment, `200` with `Idempotent-Replayed: true`; the same
key with a different body is refused, `409 idempotency_key_reused`, because
answering it with the old payment would hide the bug that sent it. Keys
belong to the account and do not expire.

`reference` (up to 100 characters) and `metadata` (up to 20 string pairs;
keys 1–40 letters, digits, `_`, `-`, `.`; values up to 500 characters) are
yours: stored as sent, returned on every read, never shown to the payer and
never used to match a transfer.

### Test mode

An API key issued with `"test": true` (`sk_test_…`, also from the console's
and the app's API key list) builds an integration without real money. It
reaches `POST /payments`, `GET /payments`, `GET /payments/{id}`,
`POST /payments/{id}/simulate` and `GET /auth/me`, and nothing else (403). Its
payments are test payments (`livemode: false`, in responses and in webhook
events): no bank notification ever settles one, the expiry sweep, totals and
reminders leave them out, they have no payer page, and a live credential
cannot see them — nor a test key a live payment. Their outcome is yours:

```jsonc
POST /payments/{id}/simulate
{ "outcome": "payment.paid" }   // or payment.needs_review, payment.expired
```

The payment takes the same transition a real one would, and its event is
delivered to the callback URL at once rather than at the next worker run. A
payment that cannot reach that outcome from where it is answers `409
not_simulable`.

### Hosted checkout

Send the payer to the payer page and get them back. Create the payment with
the URLs of your own site:

```jsonc
POST /payments
{ "amount": 42.50, "currency": "EUR", "reference": "ORD-1001",
  "successUrl": "https://shop.example/orders/1001",
  "cancelUrl": "https://shop.example/cart" }
```

then redirect the payer to `{console}/pay/{token}` (https://sto.cash/pay/… on
Cloud). The page shows the IBAN, the amount and the reference with the SEPA
QR code, offers the way back to `cancelUrl` while nothing has arrived,
refreshes itself while it waits, and sends the payer to `successUrl` a few
seconds after the payment is settled. It does not pretend to take a card: a
transfer takes what a transfer takes, so the payer may close the page and
come back to the same link.

The URLs are labels for the payer, never proof: fulfil on the signed
`payment.paid` event (see [Callbacks](#callbacks)), not on someone reaching
`successUrl`, which anybody can open. Both are absolute http(s) URLs of at
most 2000 characters, set once at creation, and shown to whoever holds the
token, so put no secret in them.

## Callbacks

An integrating service registers the URL it wants called **when it creates the
payment** — there is nothing separate to configure:

```jsonc
POST /payments
{
  "amount": 42.50,
  "currency": "EUR",
  "callbackUrl": "https://yourapp.example/paid?token={token}&amount={amount}&secret=s3cr3t"
}
```

StoCash then **POSTs an event** to that URL whenever something happens to the
payment that the integration must act on:

| Event | When |
|---|---|
| `payment.paid` | Settled — by a bank notification, or by the owner (`mark-paid`, `confirm-paid`) |
| `payment.needs_review` | Left for the owner to confirm instead of guessed |
| `payment.expired` | Nobody paid in time (or a review was dismissed after the deadline) |

```jsonc
POST https://yourapp.example/paid?token=PAYX7K29Q4M&amount=42.50&secret=s3cr3t
StoCash-Event: payment.paid
StoCash-Event-Id: evt_6f1c…_2
StoCash-Signature: t=1765972800,v1=…
{
  "id": "evt_6f1c…_2",
  "type": "payment.paid",
  "createdAt": "2026-12-17T10:00:00+00:00",
  "data": {
    "id": "6f1c…", "token": "PAYX7K29Q4M", "amount": 42.50, "currency": "EUR",
    "status": "Paid", "createdAt": "…", "expiresAt": "…", "paidAt": "…",
    "reference": "ORD-1001", "metadata": { "orderId": "1001" }, "paymentCodeId": null
  }
}
```

`data` is the payment as it is when the delivery goes out, with your
`reference` and `metadata`; the payer's name and email are never in it. The
URL's placeholders are still substituted, so a secret or an id in the query
string keeps working:

| Placeholder | |
|---|---|
| `{paymentId}` · `{token}` | Identity |
| `{amount}` · `{currency}` | Invariant formatting, so parsing is stable |
| `{status}` · `{paidAt}` | The payment's status, and a round-trip UTC timestamp |
| `{event}` | `payment.paid`, `payment.needs_review` or `payment.expired` |
| `{ownerUserId}` | The account the payment belongs to |

Substituted values are percent-encoded: a value carrying an `&` would otherwise
inject a query parameter your endpoint never expected.

**Guarantees, and the lack of them.** A payment owes one event at a time — the
latest thing that happened. A payment flagged for review and confirmed before
the first delivery owes only `payment.paid`: you learn where the payment is,
not every step it took, so read `data.status` rather than counting events.
Each event's `id` is the same on every retry and new for news; store the ids
you have handled and skip a repeat. Replaying a notification changes nothing,
so it owes nothing again. Events are delivered **after** the work that caused
them — at the end of a worker run, or right after the message on the relay;
one caused by the owner in the console or by the expiry sweep goes out with the
next worker run — with a 5-second timeout, so a slow destination never holds
mail up. A failed call (an error status, a timeout, a refused destination) is
**tried again by each following worker run, up to 24 times**, then given up.
Two processes that find the same event owed do not both make it, but a call you
answered with an error may have been acted on, so make the endpoint
idempotent. The last success is visible as `callbackNotifiedAt` on the
payment, so polling `GET /payments/{id}` remains the fallback.

> **Changed.** Deliveries used to be a `GET` for `Paid` alone, signed over the
> URL. They are now a `POST` of the event above, for all three events, signed
> over the body; an endpoint that accepted only `GET` must accept `POST`.

**Verifying the call.** Issue a signing key for your account first — deliveries
made before you do carry no signature at all:

```jsonc
POST /webhooks/secret/rotate
→ { "secret": "whsec_…", "issuedAt": "…" }
```

The key is returned by that call and never again; `GET /webhooks/secret` reports
only whether one exists and its first few characters. Rotating issues a
replacement and the previous key stops verifying immediately — that is how a
leaked one is retired, since there is nothing to revoke a signing key against.

Every request then carries a `StoCash-Signature` header:

```
StoCash-Signature: t=<unix-seconds>,v1=<hex-hmac-sha256>
```

The HMAC is computed over `{timestamp}.{body}` — the raw request body, exactly
as received — keyed with that account key. The
timestamp is inside the signed material so an old, valid call cannot be replayed
forever. Using it is optional; a secret in the query string works too, with the
caveat that URLs land in access logs and `Referer` headers while headers do not.

> **Changed.** Deliveries used to be signed with the payment's own token. The
> token is the transfer reference, it is rendered on `/pay/{token}`, and it is
> handed to the payer on purpose — so the signature did not distinguish StoCash
> from the person who owed the money, who could send your endpoint a correctly
> signed "paid" callback themselves. If you were verifying with the token,
> issue an account key and verify with that.

**Where StoCash will not call.** In `Cloud` mode the destination is checked
against loopback, `10/8`, `172.16/12`, `192.168/16`, link-local and the cloud
metadata address `169.254.169.254`, and redirects are not followed — a
user-chosen URL is otherwise a server-side request forgery vector into the
private network. In `SelfHosted` mode nothing is blocked, because calling your
own `localhost:3000` is the ordinary case.

## The payment link

`POST /payments` returns a token; `/pay/{token}` is where you send whoever owes
you. They need no account, and they pick whichever method suits them.

**SEPA QR code** — [EPC069-12](https://www.europeanpaymentscouncil.eu/document-library/guidance-documents/quick-response-code-guidelines-enable-data-capture-initiation),
the format European banking apps read to pre-fill a transfer. The payload is
built and rendered to SVG **on the server**, so no QR library reaches the
browser. The payment token goes in the unstructured *Remittance Information*
field — the same field the bank later echoes into its notification email, which
is what closes the loop back to automatic reconciliation.

The standard's constraints are enforced rather than assumed: 331 bytes counted
as UTF-8, 70 characters of beneficiary name, 140 of remittance, amount between
0.01 and 999999999.99, and structured reference and unstructured information
never both present. A payload that violates one is not rejected by a banking
app — it is scanned into a wrong transfer, which is why the builder refuses to
emit one.

**PayPal, Revolut and Satispay** — a link to the payee's profile. Only PayPal's
link carries the amount; Revolut's and Satispay's amount-carrying formats are
made inside the apps and are not stably documented, and a wrong format does not
fail — it opens a transfer with the wrong amount. So those two link to the
profile and the page states the amount beside the button. None of the three has
a reference field a QR could populate, so the token is shown alongside with an
instruction to paste it into the message.

### Where the money arrives

`POST /payout-accounts` — IBAN, account holder, PayPal, Revolut and Satispay
handles; `PUT /payout-accounts/{id}` edits one in place. Handles are accepted
however they are pasted — bare, `@handle`, or the whole profile URL.
This is the opposite end of `Payment.ExpectedPayerIban`, which records where
money is expected to come *from* so a tokenless notification can still be
matched; confusing the two would show a payer the wrong IBAN, so they live on
different entities.

One account is always the default, and a payment may name another with
`payoutAccountId` — so somebody invoicing from two accounts can choose, and
everybody else never sees the question. An account holding no method at all is
refused, as is an IBAN with no holder name or with wrong check digits (ISO 13616
mod-97), because none of them could produce a page a payer can act on. Deleting
the default hands the role to the oldest remaining account.

Every account has a **code a payer can scan** (`PayoutCode`, in the domain):
for a bank account the EPC "GiroCode" that pre-fills a SEPA transfer in the
payer's banking app — no amount, they type it — and for PayPal, Revolut and
Satispay the payment link. The phone shows it on the account's card, and
`GET /payout-accounts/{id}/wallet-pass` puts the same code on an **Apple
Wallet pass**: a generic pass, signed (detached PKCS #7) with the operator's
Pass Type ID certificate and Apple's WWDR intermediate, labelled in Italian
and English. Without the `Wallet__*` settings the route answers 501 and
`GET /wallet/status` says so, so no client offers a button that fails.

### Due dates, reminders and recurring requests

A request may carry a **due date** and the **payer's email**. With both, the
collection job (`stocash-worker collect`, hourly) emails the payer the request,
a reminder two days before it falls due, and up to three overdue notices three
days apart; after the last one it tells the owner instead and stops. Once the
money arrives — detected, or marked paid by hand — the owner is told and the
payer gets a receipt. Every number is configurable (`Collections__*`).

What to send is decided by a pure function (`CollectionPolicy`) from the log
of what was already sent (`PaymentNotice`), and each email is recorded the
moment the mail server accepts it. Running the job twice sends nothing the
second time; an email the server refused is retried on the next run. The payer
never hears from StoCash twice in a day.

A **schedule** repeats a request weekly, monthly or yearly, for a number of
times or until cancelled. Each occurrence becomes an ordinary payment with its
own token, created five days ahead of its due date, so March's transfer can
never settle April's. Monthly dates are computed from the first one, never from
the previous: "every 31st" gives 28 February and then 31 March again. Pausing
skips the occurrences that fall due meanwhile rather than billing them later.

Emails are plain text, in Italian, and carry the payment link — never an IBAN,
which a forged copy could swap.

### The public link

`sto.cash/{slug}` is a permanent page listing how to pay someone, with no
amount and no payment behind it — the "send what you like" case a payment
link cannot cover. The owner picks the name, which accounts it shows and in
what order, and an optional line for the visitor. It shows the coordinates
and nothing else: the transfer QR is emitted without an amount (EPC069-12
allows it; the banking app asks). An amount belongs to a request, and a
request has its own link, `sto.cash/pay/{token}`, with the amount and the
reference already in its QR.

It is open to anyone holding the link unless the owner sets a **six-digit
security code**. A protected page discloses nothing — not even the owner's
name — until the code is typed. The code is stored as a salted PBKDF2 hash;
five wrong answers lock the page for fifteen minutes whoever sends them, on top
of a per-caller rate limit. A correct code earns a two-hour access token,
signed with a secret that belongs to that profile alone and kept in an
httpOnly cookie scoped to the page's path. Changing or removing the code
replaces the secret, which revokes every token handed out before it.

The slug shares the site root with the console, so every application route is
reserved (`ProfileSlug`), and a web test fails if a page is added under `app/`
without being reserved there too.

### Link activity

`POST /pay/{token}/events` records that the link was opened, that a method was
chosen, that the reference was copied. The owner reads it back at
`GET /payments/{id}/activity`, on the same page where they check status.

**The payer is not a user and agreed to nothing**, so an event carries only its
kind and a timestamp — no IP address, no user agent, nothing identifying a
device. That is a deliberate ceiling, not a gap to fill later.

It is also the only write in the API an unauthenticated caller can make, which
shapes it: it is rate limited like the read beside it, a payment keeps at most
100 events (later ones are dropped, with the same answer), and it lands in its
own table with its own vocabulary so an "opened" event is structurally
incapable of looking like a reconciliation.
