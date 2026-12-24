# Configuration

Every setting, with its default. For the few a first run needs, see the [README](../README.md).

Everything is standard ASP.NET Core configuration. Precedence, highest first:

1. **Real environment variables** — how you configure production and Docker.
2. **`.env`** in the repo root — gitignored, loaded at startup, for local
   development. An environment variable already set is never overwritten.
3. **`appsettings.json`** — defaults, committed, no secrets.

Nested keys use a double underscore: `Email:Imap:Password` →
`Email__Imap__Password`.

> Secrets never belong in `appsettings.json` or in git. Start from
> [`.env.example`](../.env.example).

## Core

| Key | Default | |
|---|---|---|
| `ConnectionStrings__Default` | `Data Source=stocash.db` | SQLite file. `/data/stocash.db` in Docker. |
| `Deployment__Mode` | `SelfHosted` in `appsettings.json` | `SelfHosted` or `Cloud`. See below. |
| `Ingest__Domain` | — | Cloud only. Catch-all domain that receives forwarded notifications, e.g. `in.sto.cash`. |
| `Ingest__ServerKey` | — | Cloud only, **secret**. Key every per-mailbox ingest address is derived from. |
| `Ingest__ForwardingConfirmationTimeout` | `01:00:00` | After this, a mailbox still waiting on Google's confirmation is reported as probably blocked. |
| `Payments__Expiration` | `30.00:00:00` | How long a request with no due date stays payable and matchable. |
| `Payments__FallbackMatchWindow` | `30.00:00:00` | How far back a payment stays a tokenless candidate. A payment with a due date stays one until it expires. |
| `Payments__OverdueGrace` | `30.00:00:00` | How long past its due date a request stays payable. |
| `Security__EncryptionKey` | — | **Secret.** Base64 of 32 random bytes (`openssl rand -base64 32`). Encrypts the Gmail grants of directly connected inboxes and the sessions of connected bank accounts; unset disables both. |
| `Collections__RemindDaysBefore` | `2` | Days before the due date the reminder goes. |
| `Collections__OverdueEveryDays` | `3` | Days between overdue notices. |
| `Collections__MaxOverdue` | `3` | Overdue notices before the owner is told instead. |
| `Collections__IssueDaysBefore` | `5` | How far ahead a recurring instalment is created and its request emailed. |
| `Collections__MaxNoticesPerRun` | `200` | Emails one collection run may send; a backlog drains over a few runs. |
| `Reconciliation__MinimumScore` | `0.55` | Weighted agreement a candidate needs before it can be confirmed. |
| `Reconciliation__MinimumMargin` | `0.15` | How far ahead of the runner-up the winner must be. |
| `Reconciliation__MinimumInterpretationConfidence` | `0.35` | Below this, a match is flagged for review instead of settled. |
| `Reconciliation__KindBlockConfidence` | `0.45` | How sure the kind must be before it may block a confirmation. |
| `Reconciliation__DateTolerance` | `3.00:00:00` | How far a transaction date may sit from a payment's creation. |
| `Reconciliation__Weights__*` | `Iban 3` · `Amount 2.5` · `Reference 2` · `Counterparty 1.5` · `Date 1` · `Currency 0.5` | Relative weight of each matching signal. |
| `Parsing__Semantic__Enabled` | `true` | Turns the interpretation off, leaving deterministic extraction alone. |
| `Parsing__Semantic__MinimumRoleScore` | `0.22` | Similarity below which an amount or date gets no role. |
| `Parsing__Semantic__MinimumKindScore` | `0.22` | Similarity below which a message gets no transaction kind. |
| `Parsing__Semantic__ContextWindow` | `90` | Characters of context read around a candidate. |

**Deployment modes.** `SelfHosted` is the mode for running your own instance
against your own mailbox: your IMAP credentials already prove you can read it,
so a notification source is trusted the moment you add it and no probe is sent.
`Cloud` is the hosted shape, where one StoCash serves many customers who forward
to it — there the forwarding filter is an untrusted hop, so a source stays
`Pending` until an OTP probe round-trips through it and proves it works.

The mode also decides how strictly callback destinations are checked; see
[Callbacks](api.md#callbacks).

**Ingest addresses.** In `Cloud` mode every connected mailbox gets its own
forwarding destination, `v01<13 base32 chars>@$Ingest__Domain`, derived as a
version prefix plus the first eight bytes of
`HMACSHA256(Ingest__ServerKey, mailboxId)`. Nothing is provisioned per
customer: point an MX at `Ingest__Domain`, put a catch-all behind it, and the
address exists. It is what attributes an arriving message to an account — the
`From` header is a check, never an identifier — so one shared destination, as
earlier versions used, cannot tell two customers of the same bank apart.

Rotating `Ingest__ServerKey` means bumping `IngestAddress.CurrentVersion` in
the same change. Addresses issued under the old version stay recognisable as
StoCash's and resolve as *retired* rather than unknown, so their owners can be
told to redo the forwarding setup instead of having their mail silently
dropped. `SelfHosted` leaves both keys blank and issues no addresses at all:
the operator owns the mailbox, and there is no untrusted hop to attribute.

**Connecting a Gmail mailbox**, in the order Google imposes:

1. `POST /connected-mailboxes` — returns the ingest address. Nothing is sent.
2. The user adds that address in Gmail (Settings → Forwarding and POP/IMAP).
3. Google mails a confirmation code to it. StoCash intercepts the message,
   stores the code on that mailbox, and `GET /connected-mailboxes/{id}` shows
   it; the whole message is also in the owner's sto.cash inbox,
   `GET /connected-mailboxes/{id}/inbox`. This is the step a shared destination made impossible: the code arrives
   at the address, so with one address for everybody there was nothing saying
   whose setup it belonged to.
4. The user pastes the code into Gmail. The address is now verified, and only
   now will a filter's `forwardTo` action actually run.
5. The user writes the forwarding filter in Gmail by hand, and says how it
   picks the mail: `PUT /connected-mailboxes/{id}/probe-keywords` with the
   words it looks for (at most 5 lines of 60 characters), or none when it
   lets the `[StoCash-Verify]` marker through as an OR. A ready-made filter,
   `GET /connected-mailboxes/{id}/filter`, is optional.
6. `POST /connected-mailboxes/{id}/send-probe` — **now** the probe goes out,
   carrying the declared words. It returns through the filter and moves the
   mailbox, and every bank on it, to `Connected`. No bank is needed for this.

Steps 1–4 happen once per mailbox, which is the whole reason the address is
per mailbox rather than per source. Accounts are linked afterwards:
`PUT /payout-accounts/{id}/detection` finds or registers the bank's source on
the chosen mailbox — two accounts at one bank share it, since its mail rarely
says which account — and a source on a connected mailbox is `Connected` at
once. The probe only proves the forwarding; `firstNotificationAt` on a source
is set by the first message from the bank's own sender, which is what proves
the filter catches it.

A Workspace tenant may forbid external forwarding, in which case the
confirmation of step 3 is never delivered and nothing reports a failure. Once
`Ingest__ForwardingConfirmationTimeout` has passed, the mailbox comes back with
`forwardingBlocked: true` so the user can be told, instead of being left on a
`Pending` row for ever.

## Mail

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
| `Email__Resend__Enabled` | `false` — when `true`, Resend's HTTP API sends instead of SMTP |
| `Email__Resend__ApiKey` / `FromAddress` | — (the sender must be on a domain verified in Resend) |

For Gmail, use an [app password](https://myaccount.google.com/apppasswords) on
a dedicated account with 2-Step Verification enabled — never the account
password.

## Authentication

| Key | Default |
|---|---|
| `Auth__PublicBaseUrl` | `https://sto.cash` — origin used in emailed links |
| `Auth__SessionIdleLifetime` | `7.00:00:00` |
| `Auth__SessionAbsoluteLifetime` | `30.00:00:00` |
| `Auth__EmailVerificationLifetime` | `1.00:00:00` |
| `OAuth__RedirectBaseUrl` | `https://sto.cash` — must match what you registered |
| `OAuth__Google__ClientId` / `ClientSecret` | — |
| `OAuth__GitHub__ClientId` / `ClientSecret` | — |
| `OAuth__Apple__ClientId` / `TeamId` / `KeyId` / `PrivateKey` | — |

Leave a provider's credentials blank and it is simply not offered — there is no
separate switch to flip. Every provider's redirect URI is
`{OAuth__RedirectBaseUrl}/auth/{google|github|apple}/callback`, on the
console's origin.

**Apple.** In the Apple Developer account: an App ID with *Sign in with Apple*
enabled, a **Services ID** (that is `ClientId`, e.g. `cash.sto.signin`) with
the console's domain and the redirect URI above, and a key with *Sign in with
Apple* — its `.p8` file is `PrivateKey` (the whole PEM, or only its base64 body
on one line), its id `KeyId`, your team id `TeamId`. There is no client secret
to paste: StoCash signs a short-lived one with that key on each sign-in. Apple
returns with a form POST, which the console's callback accepts.

**The phone app** signs in through the same providers in the system's
authentication sheet. It opens the API's `/auth/{provider}/start` with
`appChallenge` (the S256 challenge of a verifier it keeps), so the app needs
the API reachable at its `StoCash.ApiBaseUrl`; the console's callback then
answers with a one-time code on `stocash://auth`, which the app trades with
its verifier at `POST /auth/app/exchange` for a session. Nothing to configure
beyond the providers themselves.

The Google client also serves the **Gmail direct connection**. In Google Cloud
Console: enable the Gmail API, add the `gmail.readonly` scope to the consent
screen, and register **both** redirect URIs on the console's origin —
`{OAuth__RedirectBaseUrl}/auth/google/callback` (sign-in) and
`{OAuth__RedirectBaseUrl}/mailboxes/google/callback` (Gmail). `gmail.readonly`
is a restricted scope: until Google verifies the app (OAuth review plus a yearly
CASA security assessment) it works only for up to 100 test users you list, and
their access expires every 7 days.

## Bank feed

| Key | Default |
|---|---|
| `EnableBanking__ApplicationId` | — leave blank to switch the bank feed off |
| `EnableBanking__PrivateKey` | — the application's private key, PEM (line breaks may be written `\n`) |
| `EnableBanking__PrivateKeyPath` | — or a path to the PEM file |
| `Banking__ConsentDays` | `180` — a bank may allow less |
| `Banking__MinSyncInterval` | `06:00:00` — PSD2 allows four unattended reads a day |
| `Banking__Lookback` | `5.00:00:00` — banks book transfers late |

Reading an account's incoming transfers is the strongest evidence sto.cash has
(`evidence: "Bank"` on the payment): account information only, through
[Enable Banking](https://enablebanking.com), read-only — nothing can move
money.

**Setting it up**

1. In Enable Banking's [control panel](https://enablebanking.com/docs/api/control-panel/),
   register an application for the Production environment. Keep its private key
   file: it signs every request.
2. Give it `{OAuth__RedirectBaseUrl}/banks/callback` as redirect URL, exactly,
   on the address you open the console at.
3. Activate it with
   [your own accounts](https://enablebanking.com/docs/api/linked-accounts/).
   It then reads only the accounts you linked, which is what a self-hosted
   instance needs; other people's accounts need a contract with Enable Banking.
4. Set these for the API (`.env`) **and** for the worker (the same `.env` when
   you run it by hand, `/etc/stocash/worker.env` on a server):

   ```ini
   OAuth__RedirectBaseUrl=https://stocash.example
   Security__EncryptionKey=
   EnableBanking__ApplicationId=
   EnableBanking__PrivateKey=
   ```

   `Security__EncryptionKey` is `openssl rand -base64 32`, the same value in
   both: the session that reads an account is kept only encrypted, and without
   the key the feed stays off. An env file holds one line per variable, so write
   the private key on one line:

   ```bash
   awk 'NF {printf "%s\\n", $0}' private.pem
   ```

5. Restart the API, connect the account from the console, then read it:

   ```bash
   docker run --rm --env-file .env -v stocash-data:/data stocash-worker bank-sync
   ```

   On a server the `stocash-bank-sync` timer does this.

`stocash-worker bank-sync` reads each account at most every `MinSyncInterval`, offers every booked credit to
the same reconciliation as an email, and keeps nothing else of the account's
history. A consent that ends (its date, or revoked at the bank) disconnects the
account instead of being retried; the owner reconnects it.
