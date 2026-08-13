# sto.cash

**Reconcile bank transfers from the notification emails you already receive.**

StoCash reads the "you have received a payment" message your bank sends,
extracts only what it needs to identify which payment it settles, and marks it
paid. No payment processor taking a cut, no Open Banking contract, no bank
credentials anywhere.

Run it yourself against your own mailbox — SQLite, one container, a systemd
timer — or use the hosted version and never hand over mailbox access at all.

> **Status: experimental MVP.** The reconciliation core is built and tested,
> but this is not yet production software. See [Project status](#project-status).

---

## What it does

Getting paid by bank transfer leaves you with a reconciliation problem: money
lands in your account, and something has to decide *which* invoice, order or
share of the rent it was for. The usual answers are a payment processor taking
a cut, an Open Banking contract, or somebody reading statements by hand.

StoCash uses the notification email your bank already sends you. That message
names the amount, and — when the payer used the reference you gave them — the
payment it belongs to. Parsing it deterministically turns "money arrived" into
"invoice 412 is paid", with no provider API, no banking licence and no
credentials shared with anyone.

```
payment provider  →  notification email  →  parse  →  match  →  Pending → Paid
```

1. You create a payment. StoCash generates a short, opaque token — `PAYX7K29Q4M`.
2. The payer puts that token in the transfer reference (*causale*).
3. Your bank emails the notification.
4. StoCash reads the token and marks the payment paid.

The token is the whole trick. It is plain alphanumeric with no punctuation
precisely so it survives a bank's reference field, which routinely strips
special characters. It encodes nothing — no user id, no payment id, no personal
data — so it is safe to hand to a payer.

> StoCash treats this as an **indirect** signal. A notification says the bank
> sent you an email, not that a provider confirmed a settlement, and the code
> never pretends otherwise.

### Two ways the email reaches it

**Your own mailbox — the self-hosted default.** You run StoCash, you own the
mailbox, you give it the IMAP credentials. Notifications arrive where they
always did and StoCash reads them in place. No forwarding, no filter, no third
party: nothing leaves your machine.

```
bank  →  your mailbox  ──IMAP──►  your StoCash
```

**A StoCash-operated mailbox — the hosted product.** You keep your mailbox to
yourself and import a filter that forwards *only* the matching notifications to
an address StoCash owns. StoCash never receives your mailbox credentials and
never sees anything you did not forward.

```
bank  →  your mailbox  →  your filter  ──forwards──►  StoCash's mailbox
```

Both paths end at the same parser; which one you use is
[`Deployment__Mode`](#core). The filter is generated for you — **Gmail**
(importable XML) and **Sieve** (Dovecot, Fastmail, …), plus plain-text
instructions for anything else — chosen deliberately because none of them
require OAuth against your account.

If you are integrating StoCash from another service, register a callback URL
when you create the payment and StoCash will call it the moment the payment is
reconciled — see [Callbacks](#callbacks).

### When the token doesn't survive

Plenty of banks never echo the reference back. StoCash handles that:

- **PDF receipts** — the text layer of an attached *contabile* is searched too
  (deterministic extraction, no OCR).
- **Per-bank templates** — paste one anonymized notification at onboarding,
  mark where the amount and IBAN appear, and StoCash learns that bank's wording.
  The same bank can have several formats; each field is matched independently.
- **IBAN fallback** — if you recorded an expected payer IBAN, a tokenless
  notification can still match it.
- **Amount + time window fallback** — as a last resort, within a configurable
  window.

Both fallbacks auto-confirm **only** when exactly one candidate matches, and
only within one account. More than one, and every candidate is flagged
`NeedsReview` for you to confirm by hand rather than guessed at. A notification
from a sender no configured source claims is never matched against anyone's
payments at all.

Reconciliation is idempotent throughout: the same notification processed twice
never double-pays, never duplicates, and never fires a callback twice.

---

## Privacy model

One invariant, and everything else follows from it:

> **StoCash only ever reads a mailbox its operator owns.**

Self-hosting, the operator is you: it is your mailbox, your credentials, your
disk. Hosted, the operator is StoCash — and it therefore has no access to your
mailbox at all, only to the messages your own filter chose to forward. There is
no Gmail OAuth, no Outlook OAuth, no "connect your inbox" button, in either
direction.

What is stored:

| Stored | Not stored |
|---|---|
| Amount, currency, provider name | Raw email bodies |
| Payment token | Attachments |
| Payer IBAN (only if you opt in) | Message contents beyond the extracted fields |
| Last-processed mailbox UID | A per-message log |

The mailbox is never modified: messages are not marked `\Seen`, not moved and
not deleted. StoCash records a single number per folder — the last UID it
processed — which is also what makes a re-run safe rather than duplicating work.

---

## Performance

The design target is a service that costs almost nothing to leave running on a
small VPS, so the work is bounded by *what arrived*, not by how much history
exists.

**Polling is proportional to new mail.** Each cycle issues a UID-range search
above the stored checkpoint, so a mailbox with 200 000 messages costs the same
as an empty one. The first time a folder is seen the checkpoint starts at its
current tip — connecting an established mailbox begins watching from now
instead of replaying years of history.

**Bodies are downloaded only when they might matter.** Envelope headers are
fetched first and checked against the configured senders; messages that do not
match advance the checkpoint and are skipped before any body or PDF is
transferred. PDF text extraction — by far the most expensive step — runs only
on messages that got that far.

**One connection, not one per cycle.** The IMAP client is a singleton holding a
persistent authenticated session, reconnecting only when the connection is
genuinely unusable. A whole cycle is bounded by `Email__Imap__CycleTimeout`, so
a stalled server cannot hold the process open.

**Nothing is resident between runs.** Ingestion is a one-shot process started
by a systemd timer: it runs, exits, and the container is removed. Between ticks
there is no .NET process at all. The API stays up to answer HTTP but sits at
**0% CPU** while idle — it is blocked in the kernel, not spinning.

**Authentication is one indexed lookup.** Credentials are opaque random tokens
verified by a single SHA-256 and a unique-index hit, not a slow KDF — the same
reason Stripe and GitHub can afford to check a long-lived key on every request.
Session and API-key prefixes route the lookup to one table instead of probing
both. Last-used tracking is deliberately coarse so a busy client does not turn
every request into a write.

**SQLite in WAL mode**, so the API serving a request and the worker writing a
reconciliation do not contend for the file.

Allocation discipline is applied where it is measurable and skipped where it is
not: token generation builds into a stack buffer, strategy registries are
`FrozenDictionary`, regexes are `[GeneratedRegex]` compiled at build time. There
is no attempt at zero-allocation code elsewhere — see
[CLAUDE.md](CLAUDE.md#performance) for the rule.

---

## Quick start

### Docker (recommended)

```bash
git clone https://github.com/giovamuge/sto.cash.git
cd sto.cash
cp .env.example .env      # fill in mail credentials
docker compose up -d --build
```

The API listens on `127.0.0.1:8080`. Put a TLS-terminating reverse proxy in
front of it — it speaks plain HTTP on purpose.

Ingestion is a **separate one-shot job**, not part of the API container. See
[deploy/README.md](deploy/README.md) to install the systemd timer.

### From source

```bash
dotnet restore
dotnet run --project src/StoCash
```

Swagger UI is served at `/swagger` in Development only.

---

## Configuration

Everything is standard ASP.NET Core configuration. Precedence, highest first:

1. **Real environment variables** — how you configure production and Docker.
2. **`.env`** in the repo root — gitignored, loaded at startup, for local
   development. An environment variable already set is never overwritten.
3. **`appsettings.json`** — defaults, committed, no secrets.

Nested keys use a double underscore: `Email:Imap:Password` →
`Email__Imap__Password`.

> Secrets never belong in `appsettings.json` or in git. Start from
> [`.env.example`](.env.example).

### Core

| Key | Default | |
|---|---|---|
| `ConnectionStrings__Default` | `Data Source=stocash.db` | SQLite file. `/data/stocash.db` in Docker. |
| `Deployment__Mode` | `SelfHosted` in `appsettings.json` | `SelfHosted` or `Cloud`. See below. |
| `Payments__Expiration` | `1.00:00:00` | How long a payment stays matchable. |
| `Payments__FallbackMatchWindow` | `48:00:00` | Window for the amount fallback. |

**Deployment modes.** `SelfHosted` is the mode for running your own instance
against your own mailbox: your IMAP credentials already prove you can read it,
so a notification source is trusted the moment you add it and no probe is sent.
`Cloud` is the hosted shape, where one StoCash serves many customers who forward
to it — there the forwarding filter is an untrusted hop, so a source stays
`Pending` until an OTP probe round-trips through it and proves it works.

The mode also decides how strictly callback destinations are checked; see
[Callbacks](#callbacks).

### Mail

IMAP is how notifications are read — your own mailbox when self-hosting, the
StoCash-operated one when hosted — and SMTP is how verification links and
probes are sent. Both are generic: any provider works, and nothing here is
Gmail-specific beyond the defaults.

| Key | Default |
|---|---|
| `Email__Imap__Enabled` | `false` |
| `Email__Imap__Host` / `Port` / `UseSsl` | `imap.gmail.com` / `993` / `true` |
| `Email__Imap__Username` / `Password` | — |
| `Email__Imap__Folder` | `INBOX` |
| `Email__Imap__CycleTimeout` | `00:02:00` |
| `Email__Smtp__Enabled` | `false` |
| `Email__Smtp__Host` / `Port` / `UseSsl` | `smtp.gmail.com` / `587` / `true` |
| `Email__Smtp__Username` / `Password` / `FromAddress` | — |

For Gmail, use an [app password](https://myaccount.google.com/apppasswords) on
a dedicated account with 2-Step Verification enabled — never the account
password.

### Authentication

| Key | Default |
|---|---|
| `Auth__PublicBaseUrl` | `https://sto.cash` — origin used in emailed links |
| `Auth__SessionIdleLifetime` | `7.00:00:00` |
| `Auth__SessionAbsoluteLifetime` | `30.00:00:00` |
| `Auth__EmailVerificationLifetime` | `1.00:00:00` |
| `OAuth__RedirectBaseUrl` | `https://sto.cash` — must match what you registered |
| `OAuth__Google__ClientId` / `ClientSecret` | — |
| `OAuth__GitHub__ClientId` / `ClientSecret` | — |

Leave a provider's credentials blank and it is simply not offered — there is no
separate switch to flip.

---

## Authentication

Three ways in, one verification path.

**Sessions.** `POST /auth/sign-in` returns an opaque token (`st_…`) to send as
`Authorization: Bearer`. Expiry slides on use within an absolute ceiling.
Revocation takes effect on the next request.

**API keys.** For scripts and third-party services: `POST /api-keys` returns a
secret (`sk_…`) **once**, scoped and optionally expiring, used as a bearer
token exactly like a session. This is the Stripe/GitHub model, with the same
guardrails — scannable prefix, scopes, last-used tracking, instant revocation.

**Google and GitHub.** Authorization-code + PKCE, written directly rather than
via the framework handlers. An external identity may open a new account freely,
but may only claim an account that already holds its email address when the
provider states that address is verified.

No JWTs anywhere. Every credential is a random opaque string, stored only as a
SHA-256 digest — a copy of the database grants nobody a working session. Sign-in
takes the same time for an unknown address as for a real one, so response
timing cannot be used to enumerate accounts.

**Email verification.** Password sign-ups receive a single-use link; signing in
through a provider that already verified the address skips it.

---

## API

| | |
|---|---|
| `POST /auth/register` · `/sign-in` · `/sign-out` · `/sign-out-everywhere` | Accounts and sessions |
| `GET /auth/me` · `/verify-email` · `POST /auth/resend-verification` | |
| `GET /auth/providers` · `/auth/{provider}/start` · `/callback` | External sign-in |
| `POST /api-keys` · `GET /api-keys` · `POST /api-keys/{id}/revoke` | API keys |
| `POST /payments` · `GET /payments` · `/payments/{id}` | Payments (accepts `callbackUrl`) |
| `POST /payments/{id}/confirm-paid` · `/dismiss-review` | Manual review |
| `POST /notification-sources` · `GET` · `/{id}` · `/{id}/filter` | Bank onboarding |
| `POST /notification-sources/{id}/templates` · `GET` · `DELETE` | Extraction templates |
| `POST /payout-accounts` · `GET` · `/{id}/default` · `DELETE /{id}` | Where money arrives |
| `GET /payments/{id}/activity` | What happened on the payment's link |
| `GET /pay/{token}` · `POST /pay/{token}/events` | **Public** — the payer's view and their activity, rate limited |
| `POST /dev/email/simulate` · `/dev/email/send-test` | **Development only** |

Everything except sign-up, sign-in, the OAuth entry points and the payer view
requires a bearer credential, and every response is scoped to the calling
account.

`GET /pay/{token}` is the one route an anonymous caller can read from. It
returns a hand-built minimal projection — amount, currency, status, expiry —
and never the owner's fields, so a field added to the payment cannot leak into
it by default. It is rate limited because a token is 40 bits: enough that
enumeration is impractical, but only while the request rate is capped.

### Postman

[`postman/StoCash.postman_collection.json`](postman/) is a runnable end-to-end
suite, not a list of examples. Run it top to bottom and it signs up, signs in,
creates a payment, reconciles it through a simulated bank notification,
registers Gmail and Sieve sources, verifies one, exercises extraction
templates, checks a payment callback fires, configures a payout account and
walks the payer's own view and activity, then mints an API key,
authenticates with it and revokes it.

```bash
npx newman run postman/StoCash.postman_collection.json \
  --env-var baseUrl=http://localhost:5145
```

77 requests, 131 assertions. The dev-only folders need
`ASPNETCORE_ENVIRONMENT=Development`.

---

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

Once the payment is reconciled, StoCash issues a `GET` to that URL with the
placeholders substituted. Everything else in the URL — including a secret you
put there to authenticate the call — is passed through untouched.

| Placeholder | |
|---|---|
| `{paymentId}` · `{token}` | Identity |
| `{amount}` · `{currency}` | Invariant formatting, so parsing is stable |
| `{status}` · `{paidAt}` | `Paid`, and a round-trip UTC timestamp |
| `{ownerUserId}` | The account the payment belongs to |

Substituted values are percent-encoded: a value carrying an `&` would otherwise
inject a query parameter your endpoint never expected.

**Guarantees, and the lack of them.** A callback fires once, on the transition
to `Paid` — replaying the same notification reports `AlreadyPaid` and does not
call again. A failed call is logged and leaves the payment `Paid`: your server
being down cannot undo a reconciliation. There is **no retry** — the outcome is
visible as `callbackNotifiedAt` on the payment, so polling `GET /payments/{id}`
remains the fallback.

**Verifying the call.** Every request carries a `StoCash-Signature` header:

```
StoCash-Signature: t=<unix-seconds>,v1=<hex-hmac-sha256>
```

The HMAC is computed over `{timestamp}.{url}` keyed with the payment's own
token — which you already hold, since creating the payment returned it. The
timestamp is inside the signed material so an old, valid call cannot be
replayed forever. Using it is optional; a secret in the query string works too,
with the caveat that URLs land in access logs and `Referer` headers while
headers do not.

**Where StoCash will not call.** In `Cloud` mode the destination is checked
against loopback, `10/8`, `172.16/12`, `192.168/16`, link-local and the cloud
metadata address `169.254.169.254`, and redirects are not followed — a
user-chosen URL is otherwise a server-side request forgery vector into the
private network. In `SelfHosted` mode nothing is blocked, because calling your
own `localhost:3000` is the ordinary case.

---

## Architecture

A modular monolith: one deployable process, one assembly per layer, with
dependencies flowing in a single direction enforced by project references — a
dependency that does not exist cannot be taken by accident.

```
src/
  StoCash                 entry point — Program.cs, appsettings
  StoCash.Worker          one-shot ingestion job (systemd timer → docker run --rm)
  StoCash.Api             minimal API endpoints, contracts, auth handler
  StoCash.Identity        Google / GitHub OAuth adapters
  StoCash.Email           IMAP / SMTP / parsing / mailbox-filter adapters
  StoCash.Application     use cases, ports (Abstractions/), messaging contracts
  StoCash.Infrastructure  EF Core, DbContext, migrations, identity stores
  StoCash.Domain          entities and invariants — no dependencies at all

tests/                    mirrors src/ one-to-one
deploy/                   systemd units, install script, operations guide
```

```
StoCash ─┬─ Api ── Email ─┬─ Application ── Infrastructure ── Domain
         └─ Identity ─────┘
```

Nothing may reference back up the chain. Ports live in
`StoCash.Application/Abstractions/`; their adapters live in `StoCash.Email` and
`StoCash.Identity`, so interfaces and implementations never share a folder.

**Persistence is mid-migration.** Payments and notification sources use EF
Core; identity uses plain `Microsoft.Data.Sqlite` with its own SQL migrator.
That is deliberate — EF Core's Native AOT support is still experimental, and
the identity schema is the pilot for moving off it. The two halves migrate
independently and sit side by side in one database.

**`StoCash.Domain` compiles with `IsAotCompatible` and zero trim/AOT
warnings.** It has no dependencies, so there is no excuse for it not to.

### Scheduled work

Scheduling belongs to the operating system, not the application. There is no
`BackgroundService`, no timer, no delay loop.
`EmailIngestionRunner.RunOnceAsync` does one pass and returns; the worker
process exits with a meaningful code and the container is removed. Between runs
nothing .NET is resident.

| Component | Lifetime | Started by |
|---|---|---|
| `stocash` (API) | resident | `docker compose up -d` |
| `stocash-worker` | one run, then exits | systemd timer → `docker run --rm` |

This is what makes moving from polling to an event-driven trigger (Gmail →
Pub/Sub → HTTP) a change of caller rather than a rewrite. See
[deploy/README.md](deploy/README.md) for exit codes, concurrency and failure
behaviour.

---

## Development

```bash
dotnet restore
dotnet build StoCash.slnx
dotnet run --project src/StoCash

for p in tests/*.Tests; do dotnet test "$p"; done
```

### Code style

Enforced by `.editorconfig` + `EnforceCodeStyleInBuild`, so violations fail the
build rather than review:

- tabs for indentation, width 4;
- maximum line width 100;
- braces on **every** control-flow statement, no exceptions (IDE0011, error);
- no file longer than 150 lines (generated migrations excepted).

```bash
dotnet tool restore
dotnet csharpier format .   # rewrite
dotnet csharpier check .    # verify only, for CI
```

### Dependencies

Package versions float (`10.*`), and every project carries a committed
`packages.lock.json`. The lock file does not stop the graph from moving — it
makes the move **reviewable**: restores keep resolving the same packages until
something actually changes, and when it does you get a diff to look at instead
of a silent difference between two builds of the same commit.

```bash
dotnet restore                              # updates the lock file if the graph moved
dotnet restore -p:RestoreLockedMode=true    # fails instead — what CI should run
dotnet restore --force-evaluate             # deliberately re-resolve and take the update
```

Commit the lock files. A restore that rewrites one is telling you a dependency
changed; read the diff before pushing it.

### Migrations

EF Core, for payments and notification sources:

```bash
dotnet ef migrations add <Name> \
  --project src/StoCash.Infrastructure --startup-project src/StoCash

dotnet ef migrations has-pending-model-changes \
  --project src/StoCash.Infrastructure --startup-project src/StoCash
```

Identity tables are plain SQL steps in
`src/StoCash.Infrastructure/Persistence/Auth/AuthSchema.cs`. Add a
`SqlMigration` with a new id; both halves are applied at startup by the API,
which is the only component allowed to change the schema.

---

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

**PayPal and Satispay** — a link carrying the amount. Neither has a reference
field a QR could populate, so the token is shown alongside with an instruction
to paste it into the message.

### Where the money arrives

`POST /payout-accounts` — IBAN, account holder, PayPal and Satispay handles.
This is the opposite end of `Payment.ExpectedPayerIban`, which records where
money is expected to come *from* so a tokenless notification can still be
matched; confusing the two would show a payer the wrong IBAN, so they live on
different entities.

One account is always the default, and a payment may name another with
`payoutAccountId` — so somebody invoicing from two accounts can choose, and
everybody else never sees the question. An account holding no method at all is
refused, as is an IBAN with no holder name, because neither could produce a
page a payer can act on.

### Link activity

`POST /pay/{token}/events` records that the link was opened, that a method was
chosen, that the reference was copied. The owner reads it back at
`GET /payments/{id}/activity`, on the same page where they check status.

**The payer is not a user and agreed to nothing**, so an event carries only its
kind and a timestamp — no IP address, no user agent, nothing identifying a
device. That is a deliberate ceiling, not a gap to fill later.

It is also the only write in the API an unauthenticated caller can make, which
shapes it: it is rate limited like the read beside it, and it lands in its own
table with its own vocabulary so an "opened" event is structurally incapable of
looking like a reconciliation.

---

## Project status

**Working:** payment creation and tokens · deterministic parsing (body,
subject, PDF attachments) · token, IBAN and amount reconciliation · manual
review · per-account scoping · IMAP ingestion with checkpointing · Gmail and
Sieve filter generation · notification-source onboarding and OTP verification ·
sessions, API keys, email verification, Google and GitHub sign-in · Docker and
systemd deployment.

**Not implemented:** real payment-provider integrations · Apple sign-in ·
SPF/DKIM/DMARC checks · AI-assisted parsing · recurring and split payments ·
payment pots.

**Known limitations:** a tokenless notification that matches no pending payment
is logged and dropped. Native AOT is not enabled — EF Core and MailKit are not
ready for it.

Recurring payments split between people (rent, bills, shared subscriptions) and
pooled payments are designed and next up.

## Frontend

A separate service under [`web/`](web/README.md) — Next.js, its own container,
its own lifecycle. The browser never holds the session token and never contacts
the API directly; see that README for why, and for the one API shape the
frontend has to adapt around.
