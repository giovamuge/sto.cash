# StoCash

StoCash is the backend service behind sto.cash.

The project is an experimental MVP for detecting and reconciling payments
through payment-provider email notifications.

The product is privacy-first and designed to eventually support self-hosting.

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

---

# Scope

Do not implement real payment-provider integrations yet.

---

# Naming

The product is sto.cash; every technical identifier (assembly, namespace,
Docker image, database, volume) is StoCash/stocash. Avoid unnecessary
punctuation in technical identifiers.

---

# Architecture

The application is a modular monolith deployed as a single process, built
from one assembly per layer. Layer boundaries are enforced by project
references: a dependency that does not exist cannot be taken by accident.

Assemblies, and the only direction dependencies may flow:

    StoCash            (entry point: Program.cs, Properties, appsettings)
      └── StoCash.Api            (minimal API endpoints + request/response contracts)
            └── StoCash.Email    (IMAP/SMTP/parsing/filter adapters)
                  └── StoCash.Application   (use cases, ports, messaging contracts)
                        └── StoCash.Infrastructure  (EF Core, DbContext, migrations)
                              └── StoCash.Domain    (entities, no dependencies)

Rules:

- StoCash.Domain has no project or package references at all.
- Never introduce a reference that points back up this chain.
- The entry-point assembly holds only hosting concerns: Program.cs,
  Properties/, appsettings*.json. No endpoints, no business logic.
- Namespaces match folders (e.g. StoCash.Application.NotificationSources).

## Ports and adapters

Interfaces belong to the layer that _needs_ the capability, implementations
to the layer that provides it. Every port lives in
StoCash.Application/Abstractions/ and is implemented in StoCash.Email:

- IEmailParser, IEmailReceiver, IMailboxEmailReceiver, IEmailSender
- IMailFilterGenerator (one implementation per FilterFormat, resolved
  through MailFilterGeneratorRegistry instead of a switch at the call site)

Interfaces and their implementations must never share a folder.

## Persistence

Application depends on Infrastructure and uses StoCashDbContext directly.
This is deliberate: it keeps the "no generic repository" rule while still
giving a single, linear dependency chain. Dependency inversion is applied
only at real external boundaries (email), not at the database.

## Composition

Each assembly owns its own DI registration through one extension method:

- AddStoCashInfrastructure(connectionString)
- AddStoCashApplication(configuration)
- AddStoCashEmail(configuration)

Program.cs calls one method per layer and never names a concrete adapter.

Do not create:

- generic repositories;
- mediator frameworks;
- service locator;
- unnecessary factories;
- unnecessary abstractions;
- microservices;
- message brokers.

Prefer simple code. New assemblies require a concrete reason, not symmetry.

---

# Domain

Payment states:

- Pending
- Paid
- Failed
- Expired
- NeedsReview — a deliberate, explicitly-requested exception to "do not
  introduce additional public states unless explicitly required" below: the
  payment could not be settled automatically and was left for manual
  confirmation (POST /payments/{id}/confirm-paid or /dismiss-review) instead
  of guessed. Two things put a payment here, both in Reconciliation below:
  a tokenless signal that could not pick one candidate over another, and the
  interpretation gate — a message whose amount matches but which reads as a
  rejection, a debit or a fee, or which was understood too weakly to act on.
  The second applies to the token path too: a token makes the _lookup_ exact,
  it does not make a rejection notice a payment confirmation.

Email connection states:

- Pending
- Connected
- Disconnected

Do not introduce additional public states unless explicitly required.

---

# Payment token

Payment tokens must:

- use a cryptographically secure random generator;
- be unpredictable;
- not contain UserId;
- not contain PaymentId;
- not contain personal information;
- be reasonably short;
- be suitable for inclusion in payment messages;
- be plain alphanumeric, no punctuation — many bank transfer reference
  (causale) fields and other provider note fields strip or reject special
  characters, and some never echo the reference back into their
  notification at all.

Example:

PAYX7K29Q4M

A dash may be added purely for display (PAY-X7K29Q4M), but the canonical
token used for storage and matching is dash-free; the parser must accept
either form and normalize to dash-free before comparing.

The token is opaque.

Do not encode structured information inside the token.

Do not encrypt user/payment data into the token.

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

User mailbox
→ user-controlled filter
→ selected payment notification
→ StoCash ingestion endpoint

StoCash receives only messages explicitly forwarded by the user.

The "StoCash ingestion endpoint" above may itself be a mailbox that StoCash
operates (e.g. an IMAP inbox StoCash owns, where users forward notifications).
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

Do not persist raw email content by default.

Extract only the information required for reconciliation.

---

# Email architecture

Email receiving and email parsing are separate concerns. Receiver internals —
the IMAP checkpoint, server-side search, the persistent connection, PDF text
extraction — are in src/StoCash.Email/CLAUDE.md.

Conceptually, for receiving:

IEmailReceiver / IMailboxEmailReceiver
→ EmailMessage
→ IEmailParser
→ PaymentNotification
→ Reconciliation
→ Payment

The payment domain must not depend on IMAP, SMTP or a specific email provider.
IMAP/SMTP-specific code stays in the Email layer behind IEmailReceiver,
IMailboxEmailReceiver and IEmailSender.

One mailbox, many customers, so which address inside it a message was
delivered to is what says whose the message is. ConnectedMailbox (Domain)
owns one derived ingest address per connected mailbox — a version prefix
plus the first eight bytes of HMACSHA256(Ingest:ServerKey, mailboxId),
base32-encoded on the Ingest:Domain catch-all. Nothing is provisioned; the
address is a pure function of the mailbox id and the inbound direction is an
indexed lookup on the stored local part, since an HMAC cannot be inverted.
IngestAddress.Resolve distinguishes three outcomes and the middle one is
the point: an address issued under a rotated key is Retired, not Unknown, so
its owner can be told to redo the setup rather than have their mail silently
dropped. ImapMessageReader reads the recipient from Delivered-To, then
X-Original-To, then the envelope To — in that order, because the receiving
MTA prepends its own Delivered-To and a forwarded message carries the
customer's own inbox further down the chain.

The unit is the mailbox, not the source: every Gmail forwarding destination
costs a full Google verification round trip, so one address per source would
charge a user three verifications for three banks. The address only has to
answer whose message this is; which bank it is is resolved afterwards, among
that account's own sources.

IMAP/SMTP credentials, and any other secret, must never be committed to the
repository. Use a local .env file (gitignored, loaded only in development)
and real environment variables in production/Docker; a real environment
variable always takes precedence over .env when both are present.

---

# Deployment modes

StoCash targets two distribution models, controlled by DeploymentOptions.Mode
(Deployment:Mode config, default Cloud):

- Cloud — StoCash operates the ingestion mailbox on behalf of many
  customers. A customer's own mailbox filter forwards notifications there,
  an untrusted hop that must be proven working (see the OTP self-test under
  Notification sources below) before a source is trusted.
- SelfHosted — the operator running the instance owns the ingestion mailbox
  directly; its IMAP credentials already prove access, whether or not a
  forwarding filter is even involved. There is no separate untrusted hop to
  verify, so a NotificationSource connects immediately and no probe is sent.

This does not change reconciliation, parsing, or the IMAP receiver — only
whether NotificationSourceService requires the OTP round-trip before
trusting a source.

---

# Notification sources (bank/provider onboarding)

NotificationSource (Domain) represents one configured sender to watch for —
a bank, PayPal, etc. — reusing the EmailConnectionState enum
(Pending/Connected/Disconnected) already defined above. Endpoints under
/notification-sources let a user register one, get a ready-to-import
filter for their own mailbox, and verify it actually works, without
StoCash ever touching that mailbox via API/OAuth (same privacy rule as
elsewhere).

Per-source extraction labels and ExtractionTemplates are in
src/StoCash.Email/Parsing/CLAUDE.md; the generated Gmail/Sieve filter formats
in src/StoCash.Email/Filters/CLAUDE.md. Every generated filter matches the
source's sender OR the [StoCash-Verify] marker, and the Gmail one must set
shouldNeverSpam — Gmail silently never forwards mail it filed as spam.

Sender matching is anchored and scoped, and both halves matter. Anchored:
MatchesSender compares the pattern against the From address's own domain as
a whole label, or against the whole address when the pattern names one — an
unanchored Contains made "@intesasanpaolo.com" match
"noreply@intesasanpaolo.com.attacker.tld", a domain anybody can register.
Scoped: only the sources belonging to the mailbox the message was delivered
to are considered, so two customers of the same bank cannot collide. The
From header is a check, never an identifier.

Verification is an active OTP self-test, not a wait for real traffic — in
Cloud mode (see Deployment modes above). A random code is sent as a probe
email (marker + code) to the mailbox the source belongs to; if the filter
works, it round-trips back to StoCash's own IMAP mailbox;
EmailIngestionPipeline checks every incoming message for a pending code
before payment parsing runs, and flips the source to Connected on match.

The probe is sent by POST /notification-sources/{id}/send-probe, not by
create. Order is the whole point: at creation the user has not been shown
the filter, let alone imported it, so a probe sent then is never forwarded
and verification hangs — which is what the default path used to do. The
sequence Google imposes is: create the ConnectedMailbox (no probe) → user
adds its ingest address in Gmail → Google mails a confirmation code to that
address, which ForwardingConfirmationService intercepts and stores on the
mailbox so it can be shown to the right person → user pastes it into Gmail
→ user imports the filter → send-probe. Steps up to the paste happen once
per mailbox; a second bank re-enters at the filter import.

Gmail only executes forwardTo for a destination address already verified
through that flow, so the confirmation is a hard prerequisite rather than a
nicety. A Workspace tenant may forbid external forwarding outright, in which
case the confirmation never arrives and nothing fails visibly; a mailbox
Pending past IngestOptions.ForwardingConfirmationTimeout is reported as
forwardingBlocked rather than left Pending for ever.

Google's confirmation runs before source matching and never reaches
reconciliation: it is Google talking about a mailbox, not a bank talking
about money.

In SelfHosted mode, NotificationSourceService skips this entirely: a
source is created already Connected and no probe email is sent — there is
no untrusted forwarding hop to prove, since the operator's own IMAP
credentials already establish mailbox access. SendProbeAsync is a no-op in
this mode.

---

# Email authentication

Future real email ingestion should support checking:

- SPF
- DKIM
- DMARC

These checks do not directly prove that a payment occurred.

They are only email authenticity signals.

Never treat SPF, DKIM or DMARC alone as payment confirmation.

---

# Payment verification

The MVP uses email notifications as an indirect signal.

When a notification successfully matches a pending payment:

Pending → Paid

The application must not claim that this is direct confirmation from the payment provider.

Keep the payment state model simple.

---

# Reconciliation

Reconciliation has two mechanisms of equal standing. The payment token is the
fast path, available when the bank echoes the reference back; multi-signal
agreement is the normal path when it does not, which in Italy is the prevailing
case rather than the exception. Neither is a degraded form of the other, and the
default weights say so: Iban 3, Amount 2.5, Reference 2, Counterparty 1.5,
Date 1, Currency 0.5 — the reference is not even the highest-weighted signal.

A parsed notification may contain:

- provider;
- token;
- amount;
- currency;
- IBAN (of the payer, when the notification carries one — e.g. from a PDF
  contabile);
- received timestamp.

A valid token must match an existing pending payment.

In Cloud mode it must also belong to the account the message was delivered
to. The token proves _which_ payment is meant, not that a payment happened,
and it is not secret: it goes in the transfer reference and is rendered on
/pay/{token}, so the payer holds it. A mismatch returns TokenOwnerMismatch
rather than TokenNotFound — the distinction separates a typo from someone
forging a notification for a payment they owe. SelfHosted skips the check:
the operator owns the ingestion mailbox, so everything in it is theirs.

When amount and currency are available, validate them as well.

## Fallback reconciliation (no token)

Some notifications never echo the causale/token anywhere (see Email
architecture, Payment token). When no token was found, PaymentCandidateResolver
loads every pending payment of the attributed owner that either matches the
notification's IBAN or matches its amount and currency exactly, and was created
within PaymentOptions.FallbackMatchWindow and has not expired.

Those candidates are ranked together by CandidateScorer rather than resolved by
ordered tiers. The score is the weighted share of the _notification's own_
signals the payment agrees with — IBAN, amount, currency, counterparty name,
transaction date, and a degraded token found in the causale. The denominator is
fixed by the notification, not by the candidate, so every candidate is judged
against the same evidence and the scores are directly comparable; a signal the
notification does not carry is absent from both sides rather than counted
against anyone. Weights live in ReconciliationOptions.Weights.

One candidate settles the notification directly. Several: the winner must clear
both MinimumScore and MinimumMargin over the runner-up, otherwise every
candidate is flagged NeedsReview rather than guessed. Zero candidates: the
notification is logged and dropped (no payment exists to attach anything to —
see Payment states, NeedsReview, for the known limitation this implies).

Ranking rather than tiering is what lets an exact amount pick the right payment
out of several sharing an IBAN — a case the old ordered tiers sent to manual
review.

The counterparty signal compares Payment.PayerName to the name a notification
carries. It may only break a tie between candidates that already agree on
amount or IBAN; it can never find, identify or settle a payment on its own, and
nothing depends on the owner having filled it in.

## The interpretation gate

TransactionGate runs across all of the above and decides how far a notification
may go, from the interpretation alone: Confirm, Review (match it, but flag it
NeedsReview for a person), or Ignore (not a payment event; touch nothing).

- A confident NotATransaction or BalanceUpdate is ignored.
- A confident Debit, Fee, Rejected or Refund may match but never settles.
- An overall confidence below MinimumInterpretationConfidence flags for review.

"Confident" means the kind confidence reached KindBlockConfidence; under it the
kind is treated as no opinion, so a misclassification costs at most a manual
confirmation. TransactionKind.Unknown — what a purely deterministic parse
produces — never blocks anything.

The token path keeps its exact, unconditional _lookup_, and a message carrying
a token is never Ignored: the strictest verdict available to it is Review. But
it is no longer unconditional in what it may do — a notification saying the
transfer was rejected must not settle the payment it names, however exact the
token.

Reconciliation must be idempotent.

Processing the same notification multiple times must not:

- create duplicate payments;
- change an already Paid payment incorrectly;
- corrupt state.

---

# Future reconciliation modes (roadmap, not implemented)

Recorded for later: support for recurring payments, and subscriptions
shared across multiple people (a recurring payment with several payers,
needing to identify which person paid a given cycle).

Recommendation for when this is designed: give each participant their own
unique per-cycle payment token, reusing the existing token-based
reconciliation as-is, rather than matching by an identity signal (email,
IBAN, PayPal name). This stays consistent with the project's existing
privacy-first/no-PII-in-token principle, and is more robust than parsing
identity data out of notifications that don't reliably contain it (see
"Email architecture" — many notifications never echo it at all). IBAN is
reliably present in bank PDF contabili (see PDF attachment extraction
above) and could be a secondary/fallback signal later, but token-per-
participant should remain the primary mechanism.

---

# Email parsing

The parser must be deterministic. Do not use an LLM, and never let any parser
decide by itself that a payment is Paid — a parser reports what it found and
how sure it is; ReconciliationService decides.

Parsing is hybrid — deterministic extraction plus a semantic n-gram
classifier; its internals, the model's design constraints and the confidence
contract are in src/StoCash.Email/Parsing/CLAUDE.md. Every failure mode must
cost a manual confirmation rather than a wrong one: a classification has to be
confident before it may block a match, and a message naming a specific payment
by token is never silently dropped.

---

# Database

Use:

- EF Core 10;
- SQLite.

Database:

stocash.db

The application should support EF Core migrations.

Do not introduce a generic repository abstraction.

Use DbContext directly where appropriate.

Everything persistence-related lives in StoCash.Infrastructure:

- Persistence/StoCashDbContext.cs — DbSets and nothing else;
- Persistence/Configurations/ — one IEntityTypeConfiguration per entity;
- Persistence/Converters/ — shared value converters and comparers;
- Persistence/Migrations/ — EF-generated, never hand-formatted.

Configurations are registered explicitly in OnModelCreating, not through
ApplyConfigurationsFromAssembly: assembly scanning is reflection the trimmer
cannot follow, and the explicit list costs nothing.

Migrations are generated with the entry-point project as startup project:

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

Performance is an architectural concern but must remain evidence-driven.

Follow four principles:

1. Allocation pressure
2. Data locality
3. Async overhead
4. Indirection cost

Do not optimize without a reason.

Do not introduce low-level optimizations merely because they are possible.

Use profiling and benchmarks when optimization becomes necessary.

Benchmark rules are in bench/CLAUDE.md; results live only in README.md.

---

## Allocations

On measured hot paths:

- avoid unnecessary allocations;
- avoid unnecessary intermediate strings;
- avoid unnecessary temporary collections;
- use pre-sized collections when useful;
- consider Span<T>/ReadOnlySpan<T>;
- consider ArrayPool<T> for reusable larger buffers.

Do not attempt zero-allocation programming throughout the application.

---

## Data locality

Prefer simple data structures.

Avoid unnecessary object graphs in high-frequency processing.

Do not use structs merely for performance.

EF Core domain entities should normally remain classes.

---

## Async

Use asynchronous APIs for I/O.

Do not use async when there is no asynchronous work.

Do not use:

- .Result
- .Wait()
- blocking equivalents

in asynchronous code.

Use ValueTask only when profiling demonstrates that it is beneficial.

Do not replace Task with ValueTask indiscriminately.

---

## Indirection

Interfaces are appropriate at real architectural boundaries.

Examples:

- IEmailReceiver
- IEmailParser
- future provider adapters

Do not add abstractions simply to increase layering.

Prefer sealed classes when inheritance is not required.

Avoid reflection in hot paths.

---

# Native AOT

The application should remain reasonably compatible with future Native AOT.

Do not enable Native AOT in the MVP.

Avoid unnecessary reflection and runtime code generation where practical.

Do not sacrifice simplicity for hypothetical AOT requirements.

StoCash.Domain sets `IsAotCompatible=true` and must build with zero trim/AOT
warnings — it has no dependencies, so there is no excuse for it not to.
The other assemblies stay opted out: EF Core, MailKit and Swashbuckle are
not trim-safe yet, and enabling the analyzers there produces only noise.
Keep the AOT-friendly habits everywhere regardless:

- `[GeneratedRegex]` over `new Regex(...)` for compile-time patterns
  (a pattern built from user configuration is the documented exception —
  see EmailFieldMatcher, which caches what it builds);
- no reflection on the request path;
- explicit DI and EF configuration registration over assembly scanning;
- `EnableConfigurationBindingGenerator` is on repo-wide. Options binding was
  the one place ordinary application code — not EF Core, not MailKit — still
  asked for runtime codegen; the source-generated binders removed every
  IL2026/IL3050 that `AddOptions().Bind()` used to raise.

Generics are not the hazard here, and should not be avoided in the name of
AOT: a generic instantiated over types known at compile time is exactly what
ILC pre-generates. Reflection and runtime codegen are the hazard. Where a
generic _is_ worth avoiding it is for a different reason — see
PrototypeClassifier, which reduces its labels to dense indices so classifying
never reaches for `EqualityComparer<T>`, and halves its similarity work in the
process.

Verified rather than assumed. Enabling the trim/AOT analyzers on every project
attributes each warning to a file:

- Domain, and every file added for semantic parsing and reconciliation
  scoring: zero;
- Infrastructure/Application/Email/Identity/Worker: three, all EF Core
  (`DbContext`, `MigrateAsync`);
- Api and the entry point: the Minimal API route registrations, which need a
  source-generated `JsonSerializerContext` to go away, plus
  `JsonStringEnumConverter`.

The parsing and scoring code is additionally proven by real ILC, not just the
analyzer: it compiles and runs under `PublishAot=true` with
`TreatWarningsAsErrors`, producing the same answers as the JIT tests. Nothing
in it depends on being JIT-compiled, so the day EF Core and the API layer are
ready, this half is already there.

---

# API

Use ASP.NET Core Minimal APIs unless there is a concrete reason to use controllers.

StoCash.Api is a class library, not a host: it declares endpoints and
contracts, and the StoCash entry-point project composes and runs them. It
references the ASP.NET Core shared framework via FrameworkReference.

Endpoint files map routes to named static handler methods rather than inline
lambda bodies, so each handler stays readable and independently reviewable.
Prefer TypedResults over Results: it keeps the returned status codes visible
in the signature and is friendlier to trimming and OpenAPI.

Endpoints must not switch on domain enums to pick behaviour — resolve a
strategy instead (see MailFilterGeneratorRegistry).

The MVP has no authentication or authorization.

Development-only endpoints must be clearly isolated and must not be enabled
in production configuration. They live in Endpoints/DevelopmentEndpoints.cs
and are mapped only when the environment is Development.

Swagger UI (Swashbuckle) is available at /swagger in Development only.

The mobile app (src/StoCash.Mobile, .NET MAUI, with its typed client in
src/StoCash.Mobile.Client) has its own constraints — no XAML, native
navigation, AOT on iOS — in src/StoCash.Mobile/CLAUDE.md. It must offer the same
features as the web console and follow the same visual design.

---

# Docker

The application must be containerizable.

Two images are produced from one Dockerfile via build targets, so they cannot
drift apart in dependency versions:

- `stocash` (target `api`) — the resident HTTP service, on the aspnet base
  image;
- `stocash-worker` (target `worker`) — the one-shot ingestion job, on the
  smaller runtime base image (it serves no HTTP and is started on every tick).

Persistent data:

/data

SQLite:

/data/stocash.db

Docker volume:

stocash-data

Both containers mount the same volume. The API owns the schema — it is the
only one that migrates, and it sets `journal_mode=WAL` so a worker run and an
HTTP request do not contend for the whole file.

---

# Scheduled work

Scheduling belongs to the operating system, never to the application.

Do not introduce:

- `BackgroundService` or `IHostedService` whose only job is to wake up
  periodically;
- `PeriodicTimer`, `Timer`, or `while (true) { await Task.Delay(...); }`;
- an in-process scheduler (Quartz, Hangfire) for periodic work.

A recurring job is an ordinary class with one method that does the work once
and returns. `EmailIngestionRunner.RunOnceAsync` is the reference shape: it
knows nothing about when or why it runs.

The trigger lives outside:

- today, `StoCash.Worker` — a console process started by a systemd timer as
  `docker run --rm`, which exits when the job is done;
- later, potentially an HTTP endpoint fed by Gmail → Pub/Sub, calling the
  same processing code with a pushed message.

Keeping the job trigger-agnostic is what makes that migration a change of
caller rather than a rewrite. Processing code must never reach for the reason
it was invoked.

The worker must:

- do the work exactly once and exit;
- let failures propagate so the exit code is honest
  (0 success, non-zero failure — see WorkerExitCode);
- never retry in-process: the schedule is the retry, and an in-process retry
  widens the window in which two runs overlap.

Overlap is prevented by systemd (a unit cannot run twice) plus a fixed
`--name` on `docker run`. Do not add an application-level lock; it would
introduce a stale-lock failure mode neither of those has.

Deployment units, install script and operational notes live in `deploy/`.

---

# Self-hosting

The application will eventually be self-hosted.

Avoid unnecessary dependencies on cloud-specific services.

The core application should be able to operate using:

- HTTP;
- SQLite;
- local filesystem;
- SMTP/IMAP adapters.

External SaaS services must be isolated behind adapters.

---

# Testing

Important domain behavior must have automated tests.

At minimum:

- payment creation;
- token generation;
- token uniqueness;
- token matching;
- amount matching;
- currency matching;
- Pending → Paid;
- invalid token;
- duplicate notification;
- already Paid payment;
- expired payment;
- idempotent reconciliation;
- fallback IBAN match (unique, ambiguous);
- fallback amount+currency+window match (unique, ambiguous, no candidate);
- multi-signal ranking: counterparty, transaction date or a mistyped reference
  each deciding between two otherwise identical candidates, and two truly
  identical candidates still ending as Ambiguous;
- the interpretation gate: a confident rejection/debit/fee/refund flags rather
  than settles, a weakly-classified one does not block, a balance notice
  touches nothing, and a token in a balance notice escalates rather than being
  ignored;
- parsing: several wordings of one event reading as the same event, in Italian
  and English; balance and commission never taken for the transaction; a
  configured label overridden when it landed on a balance; both number
  conventions; HTML-only notifications; several dates; missing counterparty,
  reference or date;
- hostile input: a notification body is chosen by whoever can get mail into the
  ingestion mailbox, so a message must never be able to end the process or the
  cycle. A digit run longer than the thread stack, and a number too large for a
  decimal, both parse to "no amount" and leave the rest of the message
  readable.

Never size a `stackalloc` from the length of anything that came out of a
message. A stack overflow cannot be caught, and because the mailbox checkpoint
only advances past a message that was handled, the message that killed the run
is re-read on the next one — one mail stopping every later mail, for good. Both
MoneyValue and ReferenceScanner cap the length before reserving the buffer, and
the patterns that feed them are bounded as well so the guarantee does not rest
on one check alone.

The phrasing tests must also pin what DeterministicEmailParser alone extracts
from those same messages (nothing), so the delta the semantic pass is
responsible for stays visible rather than becoming folklore.

Prefer unit tests for domain logic and integration tests for EF Core behavior.

## Test layout

tests/ mirrors src/ one-to-one. A test project references exactly the one
assembly it covers, so a test cannot accidentally depend on a layer its
subject does not.

Plus tests/StoCash.TestSupport: shared fakes and helpers
(SqliteTestDatabase, FakeTimeProvider, FakeEmailSender, MinimalPdfBuilder).
It is a plain library, not a test project.

tests/Directory.Build.props carries the settings common to all of them and
adds the test SDK only to projects whose name ends in `.Tests`.

tests/StoCash.Tests boots the real host with WebApplicationFactory and is
the only place composition itself is exercised: an unbound port, a handler
that cannot be bound from DI, or a broken migration chain fails there and
nowhere else. Keep at least one such smoke test.

Each project declares the namespaces it needs as global `<Using>` items in
its csproj, so test files start at the first test.

---

# Code style

These rules are mechanical and non-negotiable. They are enforced by
.editorconfig plus `EnforceCodeStyleInBuild`, so a violation fails the build
rather than waiting for review.

## Formatting

CSharpier is the formatter; it reads tabs, the 100-column limit, LF and the
rest from .editorconfig:

```bash
dotnet tool restore
dotnet csharpier format .        # rewrite
dotnet csharpier check .         # verify only
```

Generated EF migrations are exempt (.csharpierignore + `generated_code` in
.editorconfig): reformatting them only creates churn the next time EF
regenerates one.

## Braces

Every control-flow statement carries braces — `if`, `else`, `for`,
`foreach`, `while`, `using` — with no exceptions, including single
statements and early returns:

```csharp
if (payment is null)
{
    return PaymentReviewOutcome.NotFound();
}
```

This is IDE0011 at **error** severity. Do not relax it.

## File size

A file longer than **150 lines** is a signal that it holds more than one
responsibility. Split it by concern rather than raising the limit:

- entities with rich behaviour → partial class per concern
  (Payment.cs / Payment.Transitions.cs);
- services → extract the collaborator that wanted to exist
  (VerificationProbeSender out of NotificationSourceService);
- test classes → one class per behaviour group, not one per subject.

Generated migrations are exempt.

---

# Code quality

Prefer:

- explicit code;
- small methods;
- immutable data where appropriate;
- sealed classes where inheritance is unnecessary;
- dependency injection only where useful;
- clear names;
- nullable reference types;
- structured logging;
- results over exceptions for expected outcomes
  (PaymentReviewOutcome, PaymentMatchResult, ReconciliationResult) —
  exceptions are for faults, not for routine branches the caller must handle.

Avoid:

- premature abstractions;
- speculative features;
- unnecessary allocations;
- hidden global state;
- static service dependencies;
- unnecessary reflection.

Do not modify architecture without a concrete reason.

When requirements are ambiguous, choose the smallest implementation consistent
with this document.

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
