# StoCash

StoCash is the backend service behind sto.cash: an experimental MVP for
detecting and reconciling payments through payment-provider email
notifications. Privacy-first, designed to eventually support self-hosting.

---

# Product

`docs/PRODUCT.md` is the source of truth for what sto.cash is: its five
modules (Request, Collect, Detect, Reconcile, Notify), the self-hosted and
Cloud editions, evidence sources, payment codes and the order of work. Read it
before adding a feature, and place the feature in one of those modules.

Licence: FSL-1.1-ALv2 (LICENSE.md), one licence for the whole repository —
no `ee/` directory, no licence-key gating. What Cloud adds is operated
(ingest domain, verified Google app, Enable Banking contract, billing), not
withheld from the code.

---

# Redesign in progress

`docs/REDESIGN.md` is the source of truth for in-flight redesign work, and
`docs/TASKS.md` is the sequenced plan. Read them before changing anything in
reconciliation, notification sources, email ingestion or payouts. They are
referenced, not imported, because they are large and only relevant to that
work.

Security invariant, `Cloud` mode: tenant attribution comes from the ingest
address the message was delivered to, never from the `From` header. The `From`
header is a check, never an identifier. This does not apply in `SelfHosted`
mode, where the operator owns the mailbox.

Area-specific rules live next to the code and load when you work there:
src/StoCash.Application/Reconciliation, src/StoCash.Application/NotificationSources,
src/StoCash.Domain/Mailboxes, src/StoCash.Email (and Parsing/, Filters/),
src/StoCash.Mobile, web/, tests/, bench/.

---

# Scope

Do not implement real payment-provider integrations yet: sto.cash never
initiates payments, holds funds or charges cards.

The one exception is reading bank transactions through Enable Banking (PSD2
account information, read-only) as an evidence source — see docs/PRODUCT.md
§4. Payment initiation stays out of scope.

---

# Naming

The product is sto.cash; every technical identifier (assembly, namespace,
Docker image, database, volume) is StoCash/stocash. Avoid unnecessary
punctuation in technical identifiers.

---

# Architecture

A modular monolith in a single process, one assembly per layer. Layer
boundaries are enforced by project references. Dependencies flow only down:

    StoCash → StoCash.Api → StoCash.Email ─┬─ StoCash.Application
            → StoCash.Identity ────────────┤      → StoCash.Infrastructure
            → StoCash.Banking ─────────────┘      → StoCash.Domain
    StoCash.Worker → StoCash.Email, StoCash.Banking, StoCash.Identity → (the chain above)

StoCash.Identity (Google and GitHub OAuth, the Gmail authorization),
StoCash.Banking (Enable Banking, IBankFeed) and StoCash.Email are siblings:
each references only StoCash.Application, and none references another. StoCash.Worker is a second host, like the
entry point: the one-shot jobs, referencing all three siblings (Identity only
to renew a Gmail grant). Its registrations live in AddStoCashWorker, and a
test builds every job from them.

- StoCash.Domain has no project or package references at all.
- Never introduce a reference that points back up this chain.
- The entry-point assembly holds only hosting concerns: Program.cs,
  Properties/, appsettings*.json. No endpoints, no business logic.
- Namespaces match folders.
- Ports live in StoCash.Application/Abstractions/ and are implemented in
  StoCash.Email (receiving, parsing, SMTP, filters), StoCash.Identity
  (IExternalAuthProvider, IGmailAuthorization) and StoCash.Banking
  (IBankFeed). Persistence that is not a port, such as MailboxCheckpointStore,
  lives in
  StoCash.Infrastructure/Persistence, never in the Email layer. Interfaces and their implementations never share a folder.
  IMailFilterGenerator resolves through MailFilterGeneratorRegistry, not a
  switch at the call site.
- Application uses StoCashDbContext directly. This is deliberate: it keeps the
  "no generic repository" rule with a single linear dependency chain.
  Dependency inversion is applied only at real external boundaries (email),
  not at the database.
- Each assembly owns its DI registration through one `AddStoCash*` extension
  method; Program.cs calls one per layer and never names a concrete adapter.

Do not create: generic repositories; mediator frameworks; service locator;
unnecessary factories or abstractions; microservices; message brokers. New
assemblies require a concrete reason, not symmetry.

---

# Domain

Payment states: Pending, Paid, Failed, Expired, NeedsReview.
Email connection states: Pending, Connected, Disconnected.

Do not introduce additional public states unless explicitly required.
NeedsReview is the deliberate, explicitly-requested exception: the payment
could not be settled automatically and was left for manual confirmation
(POST /payments/{id}/confirm-paid or /dismiss-review) instead of guessed —
either a tokenless signal that could not pick one candidate, or the
interpretation gate (see src/StoCash.Application/Reconciliation/CLAUDE.md).
A token makes the _lookup_ exact; it does not make a rejection notice a
payment confirmation.

What proved a settlement (email, bank feed, manual) is a field on the
payment, never a new state.

A PaymentCode (docs/PRODUCT.md §5) is a price list entry the owner defines:
amount and payout account live on the server, and its public link
(`/{slug}/{code}`) accepts only labels from the URL (ref, name, email, qty). Nothing in a URL ever decides an amount or an account.

---

# Payment token

Payment tokens must:

- use a cryptographically secure random generator and be unpredictable;
- not contain UserId, PaymentId or any personal information;
- be reasonably short and suitable for inclusion in payment messages;
- be plain alphanumeric, no punctuation — many bank transfer reference
  (causale) fields strip or reject special characters, and some never echo
  the reference back at all.

Example: PAYX7K29Q4M. A dash may be added purely for display (PAY-X7K29Q4M);
the canonical token used for storage and matching is dash-free, and the parser
must accept either form and normalize before comparing.

The token is opaque. Do not encode structured information in it. Do not
encrypt user/payment data into it.

---

# Privacy

StoCash must NOT access the end user's personal mailbox.

Do not implement, against an end user's personal mailbox:

- Outlook OAuth;
- mailbox passwords (app passwords included);
- IMAP access to it;
- any Gmail scope broader than `gmail.readonly` —

except the opt-in Gmail direct connection described below, under exactly the
constraints listed there.

The intended model is:

User mailbox → user-controlled filter → selected payment notification
→ StoCash ingestion endpoint

StoCash receives only messages explicitly forwarded by the user.

The "StoCash ingestion endpoint" may itself be a mailbox that StoCash operates
(e.g. an IMAP inbox StoCash owns, where users forward notifications).
Connecting to that operational mailbox via IMAP/SMTP with a password (e.g. a
Gmail app password) is not "accessing the user's mailbox" and is allowed. It
is a transport adapter behind IEmailReceiver, not an exception to the rule
above. Neither is the Cloudflare relay (`POST /inbound/email`), which receives
forwarded mail without any mailbox at all.

**Gmail direct connection — the one owner-approved exception** (decided
2026-09-30, replacing app passwords). A user may choose, instead of
forwarding, to grant StoCash read access to their Gmail through Google's own
OAuth consent screen (MailboxMethod.Direct). Forwarding stays the default and
the recommended path. The exception holds only under all of these, and none
may be relaxed without asking the owner:

- opt-in per mailbox, through Google's consent screen; StoCash never receives
  or stores a password, and disconnecting revokes the grant at Google and
  deletes it;
- scope `gmail.readonly` only, through the Gmail API — never
  `https://mail.google.com/` (IMAP over OAuth), which also allows deletion; a
  consent where the owner unticked Gmail is revoked, not kept;
- the refresh token is stored only as AES-GCM ciphertext (SecretProtector, key
  in Security__EncryptionKey, never in the database); no key or no Google
  client disables the feature; it is never logged or returned by any route;
- Google is asked only for messages matching a configured bank's sender AND
  its keywords, received after the grant (GmailQuery); the history before
  connecting is never read;
- a revoked grant (`invalid_grant`) disconnects the mailbox instead of being
  retried;
- production use beyond Google's 100 test users requires Google's OAuth
  verification for a restricted scope, including the yearly CASA assessment.

Do not persist raw email content by default. Extract only the information
required for reconciliation.

The one exception is the owner's sto.cash inbox (InboxEntry, decided
2026-10-28): every message that reached a mailbox's ingest address is listed
for that mailbox's owner — sender, subject, date, what StoCash did with it —
so onboarding can be finished and a missed payment explained without support.
Only a provider message (Google's forwarding confirmation) keeps its body,
because the owner needs its link; a bank notification never does, its amounts,
IBANs and names live only in the payment it settled. Bodies expire after 7
days and entries after 30 (Ingest:InboxBodyRetention, Ingest:InboxRetention),
and account deletion removes them. A body is untrusted text — the From header
can be forged — so clients show it as text and never turn it into links.

The bank feed follows the same rule as email: only incoming credits are kept,
and only what reconciliation needs; the rest of the account's history is never
stored. The Enable Banking session is stored only as SecretProtector
ciphertext, never logged or returned, and an expired or revoked consent
disconnects the account instead of being retried.

---

# Email architecture

Receiving and parsing are separate concerns:

IEmailReceiver / IMailboxEmailReceiver → EmailMessage → IEmailParser
→ PaymentNotification → Reconciliation → Payment

The payment domain must not depend on IMAP, SMTP or a specific email provider;
that code stays in the Email layer behind IEmailReceiver,
IMailboxEmailReceiver and IEmailSender.

One mailbox, many customers: the address inside it a message was delivered to
says whose the message is. Each ConnectedMailbox owns one derived ingest
address (details in src/StoCash.Domain/Mailboxes/CLAUDE.md). The unit is the
mailbox, not the source: every Gmail forwarding destination costs a full
Google verification round trip, so one address per source would charge a user
three verifications for three banks.

IMAP/SMTP credentials, and any other secret, must never be committed to the
repository. Use a local .env file (gitignored, loaded only in development)
and real environment variables in production/Docker; a real environment
variable always takes precedence over .env.

---

# Deployment modes

DeploymentOptions.Mode (Deployment:Mode, default Cloud):

- Cloud — StoCash operates the ingestion mailbox for many customers. A
  customer's forwarding filter is an untrusted hop that must be proven
  working (OTP self-test) before a source is trusted.
- SelfHosted — the operator owns the ingestion mailbox; its IMAP credentials
  already prove access. A NotificationSource connects immediately and no
  probe is sent.

This changes only whether ConnectedMailboxService requires the OTP
round-trip — not reconciliation, parsing, or the IMAP receiver.

---

# Notification sources

NotificationSource (Domain) is one configured sender to watch for (a bank,
PayPal, …) on one mailbox, reusing EmailConnectionState. It is backend-only:
clients show payout accounts, and an account points at the source that
watches it (PayoutAccount.NotificationSourceId — several accounts at one bank
share one source, since its mail rarely says which account). The OTP
self-test belongs to the mailbox, and the owner writes the forwarding filter
by hand (a generated one is optional). Details, and Gmail's forwarding
confirmation, are in src/StoCash.Application/NotificationSources/CLAUDE.md.

Sender matching is anchored and scoped, and both halves matter. Anchored:
MatchesSender compares the pattern against the From address's own domain as
a whole label, or against the whole address when the pattern names one — an
unanchored Contains made "@intesasanpaolo.com" match
"noreply@intesasanpaolo.com.attacker.tld", a domain anybody can register.
Scoped: only the sources belonging to the mailbox the message was delivered
to are considered, so two customers of the same bank cannot collide.

---

# Email authentication and payment verification

Future ingestion should check SPF, DKIM and DMARC. These are only email
authenticity signals: never treat them alone as payment confirmation.

The MVP uses email notifications as an indirect signal. When a notification
matches a pending payment, Pending → Paid; the application must not claim
this is direct confirmation from the payment provider.

---

# Reconciliation (summary — mechanics in src/StoCash.Application/Reconciliation/CLAUDE.md)

- The token is the fast path; multi-signal agreement (IBAN, amount, currency,
  counterparty, date) is the normal path when the bank does not echo the
  reference — the prevailing case in Italy. Neither is a degraded form of the
  other.
- In Cloud mode a token must belong to the account the message was delivered
  to (TokenOwnerMismatch, not TokenNotFound). The token is not secret.
- When several candidates cannot be separated, flag them NeedsReview — never
  guess.
- A rejection, debit, fee or refund must never settle a payment, however
  exact the token.
- Reconciliation must be idempotent: reprocessing a notification must not
  create duplicate payments, change an already Paid payment incorrectly, or
  corrupt state.

---

# Email parsing

The parser must be deterministic. Do not use an LLM, and never let any parser
decide by itself that a payment is Paid — a parser reports what it found and
how sure it is; ReconciliationService decides. Internals are in
src/StoCash.Email/Parsing/CLAUDE.md. Every failure mode must cost a manual
confirmation rather than a wrong one.

---

# Database

EF Core 10 + SQLite (stocash.db), with migrations. No generic repository; use
DbContext directly. Everything persistence-related lives in
StoCash.Infrastructure/Persistence; StoCashDbContext holds DbSets and nothing
else, one IEntityTypeConfiguration per entity. Migrations are EF-generated,
never hand-formatted.

Configurations are registered explicitly in OnModelCreating, not through
ApplyConfigurationsFromAssembly: assembly scanning is reflection the trimmer
cannot follow, and the explicit list costs nothing.

Every `DateTimeOffset` is stored as an integer instant (UtcInstantConverter,
registered as a model convention, not per column), so SQLite can compare, sort
and index it. A date filter or ordering belongs in the query — never load rows
to sort or filter them in memory. Keep the convention: a date column that falls
back to text is one that can no longer be ordered by the database.

A query that reads and changes nothing — a public page, a list, a job deciding
what to send — is `AsNoTracking`. A job that writes many rows saves them
together, not one `SaveChanges` each, and never relies on a tracked entity
surviving a batch (the worker clears its tracker between messages).

Migrations use the entry-point project as startup project:

```bash
dotnet ef migrations add <Name> \
  --project src/StoCash.Infrastructure --startup-project src/StoCash
```

After changing any mapping, verify the model still matches:

```bash
dotnet ef migrations has-pending-model-changes \
  --project src/StoCash.Infrastructure --startup-project src/StoCash
```

---

# Performance

Evidence-driven: do not optimize without a reason, and use profiling and
benchmarks when it becomes necessary (rules in bench/CLAUDE.md; results live
only in docs/performance.md). Do not attempt zero-allocation programming throughout.
Do not use structs merely for performance; EF entities stay classes. Never
block on async (.Result, .Wait()). Use ValueTask only when profiling shows a
benefit. Prefer sealed classes. Interfaces only at real architectural
boundaries.

---

# Native AOT

Stay reasonably compatible with future Native AOT, but do not enable it in the
MVP and do not sacrifice simplicity for hypothetical AOT requirements.

StoCash.Domain sets `IsAotCompatible=true` and must build with zero trim/AOT
warnings. The other assemblies stay opted out (EF Core, MailKit and
Swashbuckle are not trim-safe yet). Keep the habits everywhere regardless:

- `[GeneratedRegex]` over `new Regex(...)` for compile-time patterns
  (a pattern built from user configuration is the documented exception —
  see EmailFieldMatcher, which caches what it builds);
- no reflection on the request path;
- explicit DI and EF configuration registration over assembly scanning;
- `EnableConfigurationBindingGenerator` stays on repo-wide.

Generics are not the hazard and should not be avoided in the name of AOT;
reflection and runtime codegen are. The parsing and scoring code is proven
under real ILC — keep it that way (details in
src/StoCash.Email/Parsing/CLAUDE.md).

---

# API

Minimal APIs. StoCash.Api is a class library, not a host. Endpoint files map
routes to named static handler methods rather than inline lambda bodies.
Prefer TypedResults over Results. Endpoints must not switch on domain enums to
pick behaviour — resolve a strategy instead (see MailFilterGeneratorRegistry).

A list that can grow is paged in the database by keyset (`?limit=` up to 200,
`?cursor=` opaque, the next one in `X-Next-Cursor`, body still an array) and,
asked for with neither parameter, returns all of it. A new list route follows
`Paging` and `PagedQuery`; it never loads a table to skip and take in memory.

Authentication is an opaque bearer credential — a user session or an API key
— resolved by StoCashAuthenticationHandler with a hash and an indexed lookup.
It is hand-written because the shipped handlers are not AOT-compatible, and it
never touches Data Protection, so there are no keys to persist. Sign-in is
email/password, Google or GitHub (StoCash.Identity). Every route that reads or
writes an owner's data requires authorization and scopes to that owner. The
anonymous routes are rate limited per visitor (/pay, /u, sign-in and sign-up,
the OAuth start and callbacks), signed and concurrency-limited
(/inbound/email) or say nothing (/health). API keys are narrowed by scope
(ApiScopes, one area per route group) and never manage keys.

Behind the proxies, a visitor is X-Forwarded-For, believed only from
Proxy:TrustedNetworks (StoCash.Api/Hosting). A new anonymous route that can be
guessed at or that sends mail gets a rate-limit policy there.

Development-only endpoints live in Endpoints/DevelopmentEndpoints.cs, are
mapped only in Development, and must not be enabled in production
configuration. Swagger UI is at /swagger in Development only.

The mobile app (src/StoCash.Mobile) must offer the same features as the web
console and follow the same visual design.

---

# Docker

Two images from one Dockerfile via build targets (`api` → `stocash`,
`worker` → `stocash-worker`), so they cannot drift apart in dependency
versions. Persistent data in /data (/data/stocash.db), volume stocash-data,
mounted by both. Nightly copies go to their own volume, stocash-backups
(`stocash-worker backup`, deploy/README.md "Backups"). The SDK is pinned in
global.json and in the build image to the same version, and the image restores
in locked mode. The API owns the schema — it is the only one that migrates —
and sets `journal_mode=WAL` so a worker run and an HTTP request do not contend
for the whole file.

---

# Scheduled work

Scheduling belongs to the operating system, never to the application.

Do not introduce:

- `BackgroundService` or `IHostedService` whose only job is to wake up
  periodically;
- `PeriodicTimer`, `Timer`, or `while (true) { await Task.Delay(...); }`;
- an in-process scheduler (Quartz, Hangfire) for periodic work.

A recurring job is an ordinary class with one method that does the work once
and returns (`EmailIngestionRunner.RunOnceAsync` is the reference shape).
Processing code must never reach for the reason it was invoked, so a future
trigger (e.g. Gmail → Pub/Sub) is a change of caller, not a rewrite.

StoCash.Worker is started by a systemd timer as `docker run --rm`. It must do
the work exactly once and exit; let failures propagate so the exit code is
honest (WorkerExitCode); never retry in-process — the schedule is the retry.
Overlap is prevented by systemd plus a fixed `--name`; do not add an
application-level lock. Deployment units and notes live in `deploy/`.

---

# Self-hosting

Avoid unnecessary dependencies on cloud-specific services. The core must run
on HTTP, SQLite, the local filesystem and SMTP/IMAP adapters. External SaaS
services must be isolated behind adapters.

---

# Testing

Important domain behavior must have automated tests; the required list and
the test layout are in tests/CLAUDE.md.

Hostile input: a notification body is chosen by whoever can get mail into the
ingestion mailbox, so a message must never be able to end the process or the
cycle. Never size a `stackalloc` from the length of anything that came out of
a message. A stack overflow cannot be caught, and because the mailbox
checkpoint only advances past a handled message, the message that killed the
run is re-read on the next one — one mail stopping every later mail, for good.
MoneyValue and ReferenceScanner cap the length before reserving the buffer,
and the patterns that feed them are bounded as well.

---

# Code style

Enforced by .editorconfig plus `EnforceCodeStyleInBuild`; a violation fails
the build. CSharpier is the formatter (`dotnet tool restore`, then
`dotnet csharpier format .` / `check .`); generated EF migrations are exempt.

Every control-flow statement carries braces, including single statements and
early returns (IDE0011 at error severity). Do not relax it.

A file longer than **150 lines** holds more than one responsibility. Split it
by concern rather than raising the limit: partial classes per concern for rich
entities (Payment.cs / Payment.Transitions.cs), extract the collaborator for
services, one test class per behaviour group. Generated migrations are exempt.

Prefer results over exceptions for expected outcomes (PaymentReviewOutcome,
PaymentMatchResult, ReconciliationResult) — exceptions are for faults. Avoid
static service dependencies and hidden global state. Do not modify
architecture without a concrete reason; when requirements are ambiguous,
choose the smallest implementation consistent with this document.

---

# Dependencies

Before adding a new NuGet package, verify it on nuget.org/NuGet API, not just
by name:

- confirm the package ID matches the project's real, official ID (a
  plausible-looking variant, e.g. an org-prefixed name, may be a squatted
  impostor of the real one-word package);
- check the listed owners match the known maintainers of the upstream
  project;
- treat a placeholder description, an anomalous version tag, or a version
  number that wins dependency resolution over all properly-published
  releases as red flags;
- prefer a package with a long, consistent release history over one with a
  suspicious high-water-mark version.

This already happened once: `UglyToad.PdfPig` (owner `grinay`, version
`1.7.0-custom-5`, placeholder description) is a squatted impostor of the
real `PdfPig` package (owners `BobLd`/`EliotJones`/`PdfPig`, Apache 2.0,
project URL github.com/UglyToad/PdfPig). Always install the real `PdfPig`
package ID.

---

# Agent skills

`.claude/skills/ponytail` is vendored from github.com/DietrichGebert/ponytail
(MIT, v5.4.0, commit c01848810e99), the skill only — not its plugin hooks.
Where it and this document disagree, this document wins: its "smallest
change" never overrides the layering, the 150-line rule or the testing
requirements above. Also useful here, installed per user rather than in the
repository: hallmark and unslop for web and mobile UI, and the built-in
security-review before anything touching authentication, ingestion or money.

<!-- rtk-instructions v2 -->
# Command output

Command output here is condensed to save tokens, keeping every signal and
dropping costly noise. Treat it as the complete result: run commands
normally, and batch related commands into one call to avoid extra turns.
Truncated results state their recovery path in their own output. Re-run a
command as `rtk bypass <cmd>` only when its result is unusable: empty when
output was clearly expected, contradicting its exit code, or garbled.
<!-- /rtk-instructions -->