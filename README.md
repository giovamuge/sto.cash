# sto.cash

**Know when you've been paid, without giving anyone access to your inbox or
your bank.**

StoCash watches for the notification emails your bank and payment providers
already send you, extracts only what it needs to match a payment, and marks it
as paid. Self-hostable, SQLite-backed, no third-party payment processor in the
middle.

> **Status: experimental MVP.** The reconciliation core is built and tested,
> but this is not yet production software. See [Project status](#project-status).

---

## How it works

```
payment provider  →  your mailbox  →  your own filter  →  StoCash mailbox
                                                              ↓
                                                     parse → reconcile
                                                              ↓
                                                    Pending → Paid
```

1. You create a payment. StoCash generates a short, opaque token — `PAYX7K29Q4M`.
2. The payer puts that token in the transfer reference (*causale*).
3. Your bank emails you a notification. A filter you import forwards **only**
   those messages to StoCash.
4. StoCash reads the token and marks the payment paid.

No provider API keys, no Open Banking contract, no screen scraping.

If you are integrating StoCash from another service, register a callback URL
when you create the payment and StoCash will call it the moment the payment is
reconciled — see [Callbacks](#callbacks).

### When the token doesn't survive

Plenty of banks never echo the reference back. StoCash handles that:

- **PDF receipts** — the text layer of an attached *contabile* is searched too
  (deterministic extraction, no OCR).
- **IBAN fallback** — if you recorded an expected payer IBAN, a tokenless
  notification can still match it.
- **Amount + time window fallback** — as a last resort, within a configurable
  window.

Both fallbacks auto-confirm **only** when exactly one candidate matches, and
only within one account. More than one, and every candidate is flagged
`NeedsReview` for you to confirm by hand rather than guessed at. A notification
from a sender no configured source claims is never matched against anyone's
payments at all.

---

## Privacy model

This is the part that shapes everything else.

**StoCash never touches your personal mailbox.** No Gmail OAuth, no Outlook
OAuth, no mailbox password, no IMAP into your account. Instead you import a
filter into your own mail provider that forwards the specific messages you
choose, and nothing else.

StoCash operates *its own* mailbox to receive them. Connecting to that one over
IMAP is a transport detail, not an exception to the rule.

What is stored:

| Stored | Not stored |
|---|---|
| Amount, currency, provider name | Raw email bodies |
| Payment token | Attachments |
| Payer IBAN (only if you opt in) | Message contents beyond the extracted fields |
| Last-processed mailbox UID | A per-message log |

Filters are generated for **Gmail** (importable XML) and **Sieve** (Dovecot,
Fastmail, …), plus plain-text instructions for anything else — deliberately,
because none of those need OAuth against your account.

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

**Deployment modes.** In `SelfHosted` you own the ingestion mailbox, so a
notification source is trusted immediately. In `Cloud` — one StoCash operating
on behalf of many customers — the forwarding hop is untrusted, so a source
stays `Pending` until an OTP probe round-trips through the filter and proves it
works.

### Mail

StoCash needs a mailbox it owns: IMAP to receive forwarded notifications, SMTP
to send verification links and probes. Both are generic — any provider works.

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
| `POST /notification-sources` · `GET /{id}` · `/{id}/filter` | Bank onboarding |
| `POST /notification-sources/{id}/templates` · `GET` · `DELETE` | Extraction templates |
| `POST /dev/email/simulate` · `/dev/email/send-test` | **Development only** |

Everything except sign-up, sign-in and the OAuth entry points requires a bearer
credential, and every response is scoped to the calling account.

### Postman

[`postman/StoCash.postman_collection.json`](postman/) is a runnable end-to-end
suite, not a list of examples. Run it top to bottom and it signs up, signs in,
creates a payment, reconciles it through a simulated bank notification,
registers Gmail and Sieve sources, verifies one, exercises extraction
templates, checks a payment callback fires, then mints an API key,
authenticates with it and revokes it.

```bash
npx newman run postman/StoCash.postman_collection.json \
  --env-var baseUrl=http://localhost:5145
```

59 requests, 96 assertions. The dev-only folders need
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
