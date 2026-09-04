# StoCash

StoCash is the backend service behind sto.cash.

The project is an experimental MVP for detecting and reconciling payments
through payment-provider email notifications.

The product is privacy-first and designed to eventually support self-hosting.

---

# Current MVP

The first goal is to validate the core payment reconciliation idea.

The MVP must be able to:

1. Create a payment.
2. Generate a cryptographically secure payment token.
3. Persist the payment using EF Core and SQLite.
4. Receive a simulated email notification.
5. Parse the notification.
6. Match the notification against a pending payment.
7. Change the payment state from Pending to Paid.

Do not implement real payment-provider integrations yet.

Real email infrastructure (IMAP receiving, SMTP sending) is now in scope,
starting with a generic configurable IMAP/SMTP adapter (see Email architecture).

Do not implement authentication yet.

Do not implement an LLM yet.

---

# Technology

- .NET 10
- ASP.NET Core
- Entity Framework Core 10
- SQLite
- C#
- Docker

The application is a modular monolith: one deployable process, split across
several assemblies so the layer boundaries are enforced by the compiler
rather than by convention.

Entry-point assembly (the deployed unit):

StoCash

Root namespace:

StoCash

---

# Naming

Product:

sto.cash

.NET assembly:

StoCash

Root namespace:

StoCash

Docker image:

stocash

SQLite database:

stocash.db

Docker volume:

stocash-data

Avoid unnecessary punctuation in technical identifiers.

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

Interfaces belong to the layer that *needs* the capability, implementations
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

## Modals

A modal is a `Sheet` — a ContentPage that declares its own presentation in its
own constructor:

    On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet)

Declared by the page rather than by whoever pushes it, which is the
arrangement trenini-app uses and the safer one: the style is a property of what
the page *is*, so it is set well before .NET MAUI builds the wrapper controller
that reads it, and it cannot be forgotten at one of several call sites.

PageSheet is what produces the depth — the presenting screen scales back and
dims behind the card, and the card can be dragged away. That transition is
UIKit's; nothing here animates anything. FullScreen, which this used first,
removes the presenting views entirely, so there is nothing left to move back.

The grabber is set on the sheet's presentation controller directly, since .NET
MAUI exposes no property for it.

A sheet is given a `Completed` callback by the screen that presents it
(`Screen.Present`), and `CompleteAsync` reports and dismisses in one act, so a
sheet cannot refresh the list underneath without closing or close without
refreshing.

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
  The second applies to the token path too: a token makes the *lookup* exact,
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

- Gmail OAuth;
- Outlook OAuth;
- mailbox passwords;
- direct mailbox access.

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
above — StoCash still never connects to a mailbox owned by an end user.

Do not persist raw email content by default.

Extract only the information required for reconciliation.

---

# Email architecture

Email receiving and email parsing are separate concerns.

Implementations:

- TestEmailReceiver — push-style, used by the dev simulation endpoint and tests.
- ImapEmailReceiver — pull-style, polls a StoCash-operated IMAP mailbox for
  messages newer than the last one processed (tracked in the database, not
  via \Seen). Generic and provider-agnostic: configured via host, port,
  SSL, username and password, so it works with Gmail (via app password) or
  any other IMAP provider without provider-specific code. No vendor API
  (e.g. no Gmail API/OAuth) is used — plain IMAP protocol only.
- SmtpEmailSender — generic SMTP sender behind IEmailSender, configured the
  same way, for future outbound payment-request emails.
- future WebhookEmailReceiver.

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

Mailbox polling is idempotent: messages are never marked \Seen; instead a
single MailboxCheckpoint row per folder tracks only the last processed UID
(no per-message log — just "the last one read", by id, nothing else, in
line with the privacy/minimal-persistence rules above). The checkpoint only
advances past a message once it has been handled successfully, so a failed
cycle naturally retries it on the next poll. Reconciliation itself is also
idempotent regardless of how many times a notification is processed.

For performance, each poll only searches UIDs above the checkpoint (a UID
range SEARCH), not the whole mailbox — cost stays proportional to new mail,
not mailbox history. The first time a folder is seen (no checkpoint row
yet), the checkpoint is bootstrapped to the folder's current tip instead of
backfilling every pre-existing message — connecting an established mailbox
starts watching from "now", not replaying its history. If UidValidity
changes (the server reassigned UIDs), the checkpoint resets to the new tip
the same way, since old UIDs are no longer comparable. Before downloading a
candidate message's full body, its envelope (From/Subject) is checked
cheaply: only messages matching a registered NotificationSource's
SenderPattern, or carrying the verification marker, are fetched in full and
returned; the rest still advance the checkpoint and are skipped before
body/PDF parsing. This mirrors the same OR condition already enforced
upstream by the generated Gmail/Sieve filters.

ImapEmailReceiver is a singleton holding one persistent, authenticated
IMAP connection reused across poll cycles — connecting and authenticating
every cycle is unnecessary read/write overhead against the mail server. A
cycle reconnects only when the existing connection actually isn't usable
(never connected yet, dropped by the server, or a command fails with a
connection-level error), retried once. Access is serialized (ImapClient
isn't safe for concurrent use); each cycle still opens its own short-lived
DbContext scope via IServiceScopeFactory, since a singleton cannot hold a
scoped DbContext directly. A whole cycle (connect/search/fetch) is bounded
by ImapReceiverOptions.CycleTimeout so a stalled connection can't hang the
background service indefinitely.

The operational mailbox is the single ingestion point regardless of how a
given account's notifications reach it: forwarded there by the user's own
mailbox filter, or received there directly (e.g. the provider's
notification address configured to this mailbox instead). Both are plain
IMAP mail to ImapEmailReceiver — no structural distinction between the two;
which one a given NotificationSource uses is just how its SenderPattern
traffic arrives, not a different code path.

Many bank notification emails never echo the transfer causale/reference back
in the email body — some only attach a PDF receipt ("contabile") that does
contain it. To handle this, ImapEmailReceiver extracts the text layer from
PDF attachments (PdfTextExtractor, text-layer only, no OCR — stays
deterministic) and DeterministicEmailParser tries body, then subject, then
each attachment text in order, stopping at the first one containing a token.
Amount/provider are read from that same source text, not always the body.

Payment tokens are plain alphanumeric (no punctuation) specifically so they
survive being typed into a causale/reference field that strips special
characters; see "Payment token" above.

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

Each source can optionally override where its own notifications carry the
amount/IBAN (AmountLabel/IbanLabel, e.g. Fineco's real notifications use
"Importo:", not the built-in "Amount:"/"Importo:" DeterministicEmailParser
already tries for everyone) — set at creation, per source, so each person
configures their own bank's wording without a code change. Left unset for
providers the built-in generic extraction already covers (the intent of
"except for specific services... handled by the service itself"). The
caller (EmailIngestionPipeline, and the dev /email/simulate endpoint)
resolves which source a message's sender matches
(NotificationSource.MatchesSender — the same substring rule used to build
its Gmail/Sieve filter), fetches that source's ExtractionTemplates, and
passes both into IEmailParser.Parse; the parser itself stays DB-free.

A single AmountLabel/IbanLabel assumes one fixed notification structure per
bank, which real bank notifications don't guarantee — the same bank sends
structurally different formats depending on transaction type (e.g. "bonifico
istantaneo" vs "bonifico SEPA"). ExtractionTemplate (Domain) covers this: a
source can have zero or more of them, each a real, self-anonymized
notification example the user pastes at onboarding with {{amount}}/{{iban}}/
{{token}} placeholders marking where those fields appear.
NotificationTemplateCompiler (Email) derives a label for each recognized
placeholder from the text immediately preceding it on the same line (bounded
to the current line/gap, not the whole paste, so it stays robust to dates/
names elsewhere in the email varying between messages) — the exact same kind
of label as AmountLabel/IbanLabel, reusing DeterministicEmailParser's
BuildLabeledRegex as-is. Matching precedence, tried per field independently:
pooled template-derived labels (every configured template, in creation
order) → the source's own AmountLabel/IbanLabel → the built-in generic
pattern. Matching is per-field, not per-whole-template: a message can pull
its amount label from one template and its IBAN label from another — there's
no need to classify "which variant is this" first. A misconfigured or
non-matching label can never make matching worse than not configuring one,
since the generic pattern is always the final fallback.

BodyText is user-provided configuration entered once during onboarding
(expected to be anonymized by the user before pasting) — the same category
as the already-stored SenderPattern/ContentKeywords, not a new exception to
"don't persist raw email content by default" below.

Two importable filter formats, chosen deliberately because neither needs
OAuth against the end user's mailbox:

- Gmail — GmailFilterXmlGenerator builds an Atom feed (Settings → Filters
  → Import filters). Schema verified against a real, confirmed-working
  Gmail export: id/updated required at both feed and entry level, plus an
  author block — Atom (RFC 4287) requires them, and Gmail's import
  silently rejects a file missing them.
- Sieve (RFC 5228) — SieveFilterGenerator builds a plain-text script for
  self-hosted/Sieve-capable providers (e.g. Dovecot+ManageSieve, Fastmail).
- Any other provider — plain-text manual instructions (criteria + forward
  address), no generated file.

Every generated filter matches the source's own sender pattern OR a fixed
subject marker ([StoCash-Verify]) — same filter, two ways in. Optional
ContentKeywords narrow the sender match further (sender AND any of these
keywords in the body) for banks whose notifications need more than a bare
domain match; Gmail expresses this via a hasTheWord query, Sieve via the
RFC 5173 body extension (only required when keywords are set).

Keep the Gmail hasTheWord query as short as valid Gmail search syntax
allows: {a b c} is documented shorthand for (a OR b OR c) — use it instead
of spelling out OR between every keyword — and from:@domain needs no
parentheses around a single value. Only quote a keyword if it's a
multi-word phrase. XML attributes here are single-quote delimited, so
escape only &, <, >, and ' — not " (double quotes stay raw and unescaped,
matching real Gmail exports; they're not the attribute delimiter).

Verification is an active OTP self-test, not a wait for real traffic — in
Cloud mode (see Deployment modes above). create sends a random code as a
probe email (marker + code) to the provided MailboxAddress; if the filter
works, it round-trips back to StoCash's own IMAP mailbox;
EmailIngestionPipeline checks every incoming message for a pending
code before payment parsing runs, and flips the source to Connected on
match. Gmail only executes forwardTo for a destination address already
verified via Gmail's own native forwarding flow — filter import alone is
not sufficient, and that prerequisite must be surfaced to the user.

In SelfHosted mode, NotificationSourceService skips this entirely: a
source is created already Connected and no probe email is sent — there is
no untrusted forwarding hop to prove, since the operator's own IMAP
credentials already establish mailbox access. ResendVerificationAsync is a
no-op in this mode.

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

The payment token is the primary reconciliation mechanism.

A parsed notification may contain:

- provider;
- token;
- amount;
- currency;
- IBAN (of the payer, when the notification carries one — e.g. from a PDF
  contabile);
- received timestamp.

A valid token must match an existing pending payment.

When amount and currency are available, validate them as well.

## Fallback reconciliation (no token)

Some notifications never echo the causale/token anywhere (see Email
architecture, Payment token). When no token was found, PaymentCandidateResolver
loads every pending payment of the attributed owner that either matches the
notification's IBAN or matches its amount and currency exactly, and was created
within PaymentOptions.FallbackMatchWindow and has not expired.

Those candidates are ranked together by CandidateScorer rather than resolved by
ordered tiers. The score is the weighted share of the *notification's own*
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

The token path keeps its exact, unconditional *lookup*, and a message carrying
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

## Recurring payment groups (requested, not designed yet)

A group is a recurring obligation — a subscription, rent, a utility bill —
that mints one payment per cycle. Backend and frontend both. The open design
question is not the schedule but the token: each cycle needs its own, and with
several payers each participant needs their own per cycle, which is what the
recommendation below already argues for.

Scheduling belongs outside the process, as everything else here does: a group
is a row, and the existing worker tick is what notices a cycle is due. Do not
add an in-process scheduler for it.

## Payment reminders (requested, not designed yet)

Automatic reminders to pay, over more channels than email. Ranked by how well
each fits the privacy model rather than by how easy it is:

- Email — already possible; SmtpEmailSender exists and the address is already
  held for the payer's link.
- iOS Shortcuts / App Intents — the mobile app exposes an intent, and a
  Shortcuts automation on the *owner's* phone sends the message from their own
  WhatsApp, iMessage or anything else installed. StoCash never learns the
  payer's number, and no third-party API is involved. This is the option most
  consistent with the privacy rules above, and it should be designed first
  rather than last.
- Telegram bot — free, no approval, no business account. The payer opts in by
  starting the bot, so StoCash holds a chat id the payer chose to give it.
- WhatsApp — only through the Meta Cloud API, with pre-approved template
  messages and a business account. It also means storing payers' phone
  numbers, which is a category of personal data this project does not hold
  today. Weigh that before promising it.
- SMS — a paid gateway and the same phone-number problem, with none of
  WhatsApp's reach.
- Calendar invitation (.ics) attached to the payment link — no channel to
  integrate, no data to store, and the reminder lives in the payer's own
  calendar. Cheap, and worth considering before any messaging API.

Whatever is chosen, a reminder must never assert that a payment is late on the
strength of a missing notification: the absence of an email is not evidence of
non-payment, and the same caution the reconciliation rules apply to email as a
signal applies here.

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

Parsing is hybrid, split by what each half is actually good at. Both halves
run on every message and are merged by NotificationMerge:

- Deterministic (StoCash.Email/Parsing/Text/) finds everything with a shape:
  amounts in either convention (1.250,00 and 1,250.00) with a currency symbol
  or ISO code on either side, dates (numeric, ISO, spelled-out, with optional
  time), IBANs, transaction identifiers (TRN/CRO/...), the causale, the
  counterparty cue, and the payment token. HTML is flattened to text first
  (PlainTextExtractor) — block tags become newlines, because the line a number
  sits on is what bounds its context.
- Semantic (StoCash.Email/Parsing/Semantic/) decides what those values *mean*:
  which amount is the transaction rather than the balance or the commission,
  which date is the movement's, and what kind of event the message announces
  (TransactionKind: Credit/Debit/Refund/Fee/Rejected/BalanceUpdate/
  NotATransaction/Unknown).

DeterministicEmailParser is unchanged and still the authority on configured
labels and ExtractionTemplates: an explicit label is a user stating where their
bank puts things and nothing inferred may overrule it. The single exception is
the one thing a label cannot check about itself — when the interpretation
recognised the labelled number as a fee or a balance *and* identified a
different number as the transaction, the interpretation wins ("Importo
commissioni" matches an "Importo" label perfectly).

## The semantic model

Nearest-prototype classification over character 4-grams, word unigrams and word
bigrams, TF-IDF weighted, cosine similarity, fitted at construction from
corpora that live in the repository (IntentPrototypes, AmountRolePrototypes,
DateRolePrototypes — Italian and English). Adding a bank's wording means adding
a line to one of those lists, and it improves every source at once. That is the
point: do not add a per-bank parser or a per-phrasing regex.

Deliberately *not* a transformer (MiniLM / E5-small / BGE-small). Those need
ONNX Runtime plus a downloaded model file, ~150-250 MB resident and 10-40 ms
per inference; the ingestion worker is a `docker run --rm` per systemd tick, so
it would pay the model load on every run and never amortise it. The task here
is a closed set of intents over banking vocabulary in two languages, which is
where lexical features are strong. What produces the context sensitivity is not
the encoder but where it is applied: every candidate is classified from a
window bounded by the sentence *and* by its neighbouring candidates, so
"Commissione di 2 EUR sul bonifico di 50 EUR" gives each amount only the words
that qualify it. Trailing context is weighted well below leading context.

Measured (see Performance below): ~230 KB resident, 225 us to train the
classifiers and 205 us to interpret a realistic notification in steady state,
against 1.5 us for the deterministic parser alone. No model file, no download,
no native dependency. Do not quote figures here — they belong in the benchmark
results, which are the ones that get re-run.

The encoder sits behind its own seam (NGramFeatures -> NGramVectorizer ->
SparseVector -> PrototypeClassifier). Introducing an ONNX sentence encoder
later is one class and changes nothing above it. Do not spread the encoder's
representation beyond that seam.

Out-of-vocabulary features are dropped rather than kept at a default weight:
they can only contribute zero to a similarity, so keeping them would inflate
the query's norm and depress every score in proportion to how much unrelated
prose surrounded the candidate.

## Confidence

PaymentNotification carries a NotificationConfidence (overall plus per-field:
kind, amount, counterparty, reference), all in [0, 1]. Its default is
`Certain`, so a notification built the old way — and the token path — behaves
exactly as before. Every threshold is configurable
(SemanticParsingOptions, ReconciliationOptions); none is a literal at a call
site.

Every failure mode must cost a manual confirmation rather than a wrong one. A
classification has to be confident before it may block a match, and a message
naming a specific payment by token is never silently dropped.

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

bench/StoCash.Benchmarks (BenchmarkDotNet) covers the reconciliation path:
parsing a notification, matching it against a SQLite database by candidate
count, and the cost a worker tick pays before it does any work. It sits outside
tests/ on purpose — tests/ mirrors src/ one-to-one, and a benchmark is not a
test of anything.

Two rules for it, both learned by getting them wrong:

- `-- --check` asserts every benchmark reaches the branch its name claims. A
  benchmark whose fixture stops producing an ambiguous match still reports a
  clean timing, of the wrong code, and nothing else would notice.
- The fixture clears the EF change tracker after seeding. Leaving it full made
  the token path appear to scale with the number of pending payments, because
  SaveChanges walks the tracker — a property of the fixture, not of the code.

Reconciliation is not repeatable (settling a payment twice measures
AlreadyPaid), so those benchmarks run one invocation per iteration and rebuild
between them. That is noisy by construction: report medians, and treat the
allocation figures — which are deterministic — as the sturdier signal.

Results live in README.md under Performance -> Benchmarks, and are expected to
be re-run and updated when that path changes. Do not restate them anywhere
else; two copies of a number drift.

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
generic *is* worth avoiding it is for a different reason — see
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

---

# Mobile app

src/StoCash.Mobile is a .NET MAUI app for iOS and Android, with
src/StoCash.Mobile.Client holding the typed API client it talks through. It
reuses StoCash.Domain for the enums it displays and nothing else from the
backend: a phone has no business referencing EF Core.

Fixed constraints, all deliberate:

- No XAML, and no XML of any kind. Views are C# markup. Android permissions
  are assembly attributes rather than an AndroidManifest, and
  `EnableDefaultXamlItems` is off so the rule is structural rather than a
  habit. The one exception is Platforms/iOS/Info.plist, which the OS reads
  before any managed code runs.
- No Shell, but no custom navigation either. Sections are a TabbedPage of
  NavigationPages — `UITabBarController` holding `UINavigationController`s.
  Shell is the superstructure (its own router, its own rendering);
  NavigationPage and TabbedPage are thin wrappers over the platform's real
  controllers, which is a different thing and the one to prefer.

  This replaced a hand-written Navigator + NavigationHost + SectionBar, about
  490 lines that reimplemented a navigation controller — including a large
  title faded against scroll offset. Everything it did the platform already
  does, and what it could not do at all is the part people notice: the
  interactive swipe-back gesture, the title shrinking into the bar, the
  translucent bar materials.

  TabbedPage's known cost is that it constructs every tab at startup. Screen
  defers building its content to first appearance, which is what removes it.
- Native AOT on iOS (`PublishAot`); Android publishes trimmed with a profiled
  Mono AOT instead, since ILC does not target it.
- Italian and English, from the same key set the web console uses. See
  Ui/Localization/Strings.

## Running it

`scripts/mobile.sh {ios|android} [device] [--logs] [--release]` builds,
installs and launches, booting a simulator or emulator first if none is
running. The VS Code tasks and the two `maui` launch configurations call the
same script rather than restating the commands, so a bare terminal and the
editor cannot drift apart.

## Layout and performance

.NET MAUI's performance guidance is followed literally, and it is narrower
than "prefer Grid": the rules that matter are don't wrap a single child,
don't rebuild a Grid out of stacked layouts, and reduce element count.

- A form is one Grid, a row per line — Forms.Page. A stack of label/field
  stacks is the exact shape the guidance names as wasteful, and it was how
  every form here was written first.
- Spacing is margins, never filler views. A spacer is an element the layout
  pass measures and arranges in order to draw nothing.
- Nothing wraps a single child. The navigation host puts each screen straight
  into its own middle row rather than into a ContentView slot.
- A DataTemplate is worth more than a screen is: it is instantiated per
  visible cell and again on every recycle. PaymentRow and the sources row are
  each one Grid with no nested layout.
- A VerticalStackLayout holding a genuine one-dimensional list stays a
  VerticalStackLayout. Converting those to Grid removes nothing and reads
  worse.

Every binding is a compiled binding (the `static` lambda overload of
SetBinding). String binding paths are reflection and must not appear.

## Large titles

`Chrome.Stack` turns on `SetPrefersLargeTitles`, and a root page asks for
`LargeTitleDisplayMode.Always`. UIKit then shrinks the title into the bar on
scroll and restores it on the way back — the real transition, not a cross-fade
of two labels, which is what this app carried before the move to
NavigationPage.

A pushed page passes through `Chrome.Detail` and asks for `Never`: the large
title belongs to the root of a section, not to every step inside it.

The bars take the page's own background (`Theme.Paper.P100`) so the status bar,
the navigation bar and the content read as one surface — verified by sampling
the rendered frame, not by eye. The separator under the bar is UIKit's, and so
is the tab bar's translucency; neither is worth overriding.

## Modals

Sheets are presented with UIModalPresentationStyle.PageSheet — what Mail
presents New Message as. The screen behind scales back and dims, which is
UIKit's depth effect and not something to reimplement. FullScreen removes the
presenting views entirely, so there is nothing left to move back and no way
out but the button.

The grabber is set on the sheet's presentation controller directly, since .NET
MAUI exposes no property for it.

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
  The second applies to the token path too: a token makes the *lookup* exact,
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

- Gmail OAuth;
- Outlook OAuth;
- mailbox passwords;
- direct mailbox access.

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
above — StoCash still never connects to a mailbox owned by an end user.

Do not persist raw email content by default.

Extract only the information required for reconciliation.

---

# Email architecture

Email receiving and email parsing are separate concerns.

Implementations:

- TestEmailReceiver — push-style, used by the dev simulation endpoint and tests.
- ImapEmailReceiver — pull-style, polls a StoCash-operated IMAP mailbox for
  messages newer than the last one processed (tracked in the database, not
  via \Seen). Generic and provider-agnostic: configured via host, port,
  SSL, username and password, so it works with Gmail (via app password) or
  any other IMAP provider without provider-specific code. No vendor API
  (e.g. no Gmail API/OAuth) is used — plain IMAP protocol only.
- SmtpEmailSender — generic SMTP sender behind IEmailSender, configured the
  same way, for future outbound payment-request emails.
- future WebhookEmailReceiver.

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

Mailbox polling is idempotent: messages are never marked \Seen; instead a
single MailboxCheckpoint row per folder tracks only the last processed UID
(no per-message log — just "the last one read", by id, nothing else, in
line with the privacy/minimal-persistence rules above). The checkpoint only
advances past a message once it has been handled successfully, so a failed
cycle naturally retries it on the next poll. Reconciliation itself is also
idempotent regardless of how many times a notification is processed.

For performance, each poll only searches UIDs above the checkpoint (a UID
range SEARCH), not the whole mailbox — cost stays proportional to new mail,
not mailbox history. The first time a folder is seen (no checkpoint row
yet), the checkpoint is bootstrapped to the folder's current tip instead of
backfilling every pre-existing message — connecting an established mailbox
starts watching from "now", not replaying its history. If UidValidity
changes (the server reassigned UIDs), the checkpoint resets to the new tip
the same way, since old UIDs are no longer comparable. Before downloading a
candidate message's full body, its envelope (From/Subject) is checked
cheaply: only messages matching a registered NotificationSource's
SenderPattern, or carrying the verification marker, are fetched in full and
returned; the rest still advance the checkpoint and are skipped before
body/PDF parsing. This mirrors the same OR condition already enforced
upstream by the generated Gmail/Sieve filters.

ImapEmailReceiver is a singleton holding one persistent, authenticated
IMAP connection reused across poll cycles — connecting and authenticating
every cycle is unnecessary read/write overhead against the mail server. A
cycle reconnects only when the existing connection actually isn't usable
(never connected yet, dropped by the server, or a command fails with a
connection-level error), retried once. Access is serialized (ImapClient
isn't safe for concurrent use); each cycle still opens its own short-lived
DbContext scope via IServiceScopeFactory, since a singleton cannot hold a
scoped DbContext directly. A whole cycle (connect/search/fetch) is bounded
by ImapReceiverOptions.CycleTimeout so a stalled connection can't hang the
background service indefinitely.

The operational mailbox is the single ingestion point regardless of how a
given account's notifications reach it: forwarded there by the user's own
mailbox filter, or received there directly (e.g. the provider's
notification address configured to this mailbox instead). Both are plain
IMAP mail to ImapEmailReceiver — no structural distinction between the two;
which one a given NotificationSource uses is just how its SenderPattern
traffic arrives, not a different code path.

Many bank notification emails never echo the transfer causale/reference back
in the email body — some only attach a PDF receipt ("contabile") that does
contain it. To handle this, ImapEmailReceiver extracts the text layer from
PDF attachments (PdfTextExtractor, text-layer only, no OCR — stays
deterministic) and DeterministicEmailParser tries body, then subject, then
each attachment text in order, stopping at the first one containing a token.
Amount/provider are read from that same source text, not always the body.

Payment tokens are plain alphanumeric (no punctuation) specifically so they
survive being typed into a causale/reference field that strips special
characters; see "Payment token" above.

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

Each source can optionally override where its own notifications carry the
amount/IBAN (AmountLabel/IbanLabel, e.g. Fineco's real notifications use
"Importo:", not the built-in "Amount:"/"Importo:" DeterministicEmailParser
already tries for everyone) — set at creation, per source, so each person
configures their own bank's wording without a code change. Left unset for
providers the built-in generic extraction already covers (the intent of
"except for specific services... handled by the service itself"). The
caller (EmailIngestionPipeline, and the dev /email/simulate endpoint)
resolves which source a message's sender matches
(NotificationSource.MatchesSender — the same substring rule used to build
its Gmail/Sieve filter), fetches that source's ExtractionTemplates, and
passes both into IEmailParser.Parse; the parser itself stays DB-free.

A single AmountLabel/IbanLabel assumes one fixed notification structure per
bank, which real bank notifications don't guarantee — the same bank sends
structurally different formats depending on transaction type (e.g. "bonifico
istantaneo" vs "bonifico SEPA"). ExtractionTemplate (Domain) covers this: a
source can have zero or more of them, each a real, self-anonymized
notification example the user pastes at onboarding with {{amount}}/{{iban}}/
{{token}} placeholders marking where those fields appear.
NotificationTemplateCompiler (Email) derives a label for each recognized
placeholder from the text immediately preceding it on the same line (bounded
to the current line/gap, not the whole paste, so it stays robust to dates/
names elsewhere in the email varying between messages) — the exact same kind
of label as AmountLabel/IbanLabel, reusing DeterministicEmailParser's
BuildLabeledRegex as-is. Matching precedence, tried per field independently:
pooled template-derived labels (every configured template, in creation
order) → the source's own AmountLabel/IbanLabel → the built-in generic
pattern. Matching is per-field, not per-whole-template: a message can pull
its amount label from one template and its IBAN label from another — there's
no need to classify "which variant is this" first. A misconfigured or
non-matching label can never make matching worse than not configuring one,
since the generic pattern is always the final fallback.

BodyText is user-provided configuration entered once during onboarding
(expected to be anonymized by the user before pasting) — the same category
as the already-stored SenderPattern/ContentKeywords, not a new exception to
"don't persist raw email content by default" below.

Two importable filter formats, chosen deliberately because neither needs
OAuth against the end user's mailbox:

- Gmail — GmailFilterXmlGenerator builds an Atom feed (Settings → Filters
  → Import filters). Schema verified against a real, confirmed-working
  Gmail export: id/updated required at both feed and entry level, plus an
  author block — Atom (RFC 4287) requires them, and Gmail's import
  silently rejects a file missing them.
- Sieve (RFC 5228) — SieveFilterGenerator builds a plain-text script for
  self-hosted/Sieve-capable providers (e.g. Dovecot+ManageSieve, Fastmail).
- Any other provider — plain-text manual instructions (criteria + forward
  address), no generated file.

Every generated filter matches the source's own sender pattern OR a fixed
subject marker ([StoCash-Verify]) — same filter, two ways in. Optional
ContentKeywords narrow the sender match further (sender AND any of these
keywords in the body) for banks whose notifications need more than a bare
domain match; Gmail expresses this via a hasTheWord query, Sieve via the
RFC 5173 body extension (only required when keywords are set).

Keep the Gmail hasTheWord query as short as valid Gmail search syntax
allows: {a b c} is documented shorthand for (a OR b OR c) — use it instead
of spelling out OR between every keyword — and from:@domain needs no
parentheses around a single value. Only quote a keyword if it's a
multi-word phrase. XML attributes here are single-quote delimited, so
escape only &, <, >, and ' — not " (double quotes stay raw and unescaped,
matching real Gmail exports; they're not the attribute delimiter).

Verification is an active OTP self-test, not a wait for real traffic — in
Cloud mode (see Deployment modes above). create sends a random code as a
probe email (marker + code) to the provided MailboxAddress; if the filter
works, it round-trips back to StoCash's own IMAP mailbox;
EmailIngestionPipeline checks every incoming message for a pending
code before payment parsing runs, and flips the source to Connected on
match. Gmail only executes forwardTo for a destination address already
verified via Gmail's own native forwarding flow — filter import alone is
not sufficient, and that prerequisite must be surfaced to the user.

In SelfHosted mode, NotificationSourceService skips this entirely: a
source is created already Connected and no probe email is sent — there is
no untrusted forwarding hop to prove, since the operator's own IMAP
credentials already establish mailbox access. ResendVerificationAsync is a
no-op in this mode.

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

The payment token is the primary reconciliation mechanism.

A parsed notification may contain:

- provider;
- token;
- amount;
- currency;
- IBAN (of the payer, when the notification carries one — e.g. from a PDF
  contabile);
- received timestamp.

A valid token must match an existing pending payment.

When amount and currency are available, validate them as well.

## Fallback reconciliation (no token)

Some notifications never echo the causale/token anywhere (see Email
architecture, Payment token). When no token was found, PaymentCandidateResolver
loads every pending payment of the attributed owner that either matches the
notification's IBAN or matches its amount and currency exactly, and was created
within PaymentOptions.FallbackMatchWindow and has not expired.

Those candidates are ranked together by CandidateScorer rather than resolved by
ordered tiers. The score is the weighted share of the *notification's own*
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

The token path keeps its exact, unconditional *lookup*, and a message carrying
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

## Recurring payment groups (requested, not designed yet)

A group is a recurring obligation — a subscription, rent, a utility bill —
that mints one payment per cycle. Backend and frontend both. The open design
question is not the schedule but the token: each cycle needs its own, and with
several payers each participant needs their own per cycle, which is what the
recommendation below already argues for.

Scheduling belongs outside the process, as everything else here does: a group
is a row, and the existing worker tick is what notices a cycle is due. Do not
add an in-process scheduler for it.

## Payment reminders (requested, not designed yet)

Automatic reminders to pay, over more channels than email. Ranked by how well
each fits the privacy model rather than by how easy it is:

- Email — already possible; SmtpEmailSender exists and the address is already
  held for the payer's link.
- iOS Shortcuts / App Intents — the mobile app exposes an intent, and a
  Shortcuts automation on the *owner's* phone sends the message from their own
  WhatsApp, iMessage or anything else installed. StoCash never learns the
  payer's number, and no third-party API is involved. This is the option most
  consistent with the privacy rules above, and it should be designed first
  rather than last.
- Telegram bot — free, no approval, no business account. The payer opts in by
  starting the bot, so StoCash holds a chat id the payer chose to give it.
- WhatsApp — only through the Meta Cloud API, with pre-approved template
  messages and a business account. It also means storing payers' phone
  numbers, which is a category of personal data this project does not hold
  today. Weigh that before promising it.
- SMS — a paid gateway and the same phone-number problem, with none of
  WhatsApp's reach.
- Calendar invitation (.ics) attached to the payment link — no channel to
  integrate, no data to store, and the reminder lives in the payer's own
  calendar. Cheap, and worth considering before any messaging API.

Whatever is chosen, a reminder must never assert that a payment is late on the
strength of a missing notification: the absence of an email is not evidence of
non-payment, and the same caution the reconciliation rules apply to email as a
signal applies here.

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

Parsing is hybrid, split by what each half is actually good at. Both halves
run on every message and are merged by NotificationMerge:

- Deterministic (StoCash.Email/Parsing/Text/) finds everything with a shape:
  amounts in either convention (1.250,00 and 1,250.00) with a currency symbol
  or ISO code on either side, dates (numeric, ISO, spelled-out, with optional
  time), IBANs, transaction identifiers (TRN/CRO/...), the causale, the
  counterparty cue, and the payment token. HTML is flattened to text first
  (PlainTextExtractor) — block tags become newlines, because the line a number
  sits on is what bounds its context.
- Semantic (StoCash.Email/Parsing/Semantic/) decides what those values *mean*:
  which amount is the transaction rather than the balance or the commission,
  which date is the movement's, and what kind of event the message announces
  (TransactionKind: Credit/Debit/Refund/Fee/Rejected/BalanceUpdate/
  NotATransaction/Unknown).

DeterministicEmailParser is unchanged and still the authority on configured
labels and ExtractionTemplates: an explicit label is a user stating where their
bank puts things and nothing inferred may overrule it. The single exception is
the one thing a label cannot check about itself — when the interpretation
recognised the labelled number as a fee or a balance *and* identified a
different number as the transaction, the interpretation wins ("Importo
commissioni" matches an "Importo" label perfectly).

## The semantic model

Nearest-prototype classification over character 4-grams, word unigrams and word
bigrams, TF-IDF weighted, cosine similarity, fitted at construction from
corpora that live in the repository (IntentPrototypes, AmountRolePrototypes,
DateRolePrototypes — Italian and English). Adding a bank's wording means adding
a line to one of those lists, and it improves every source at once. That is the
point: do not add a per-bank parser or a per-phrasing regex.

Deliberately *not* a transformer (MiniLM / E5-small / BGE-small). Those need
ONNX Runtime plus a downloaded model file, ~150-250 MB resident and 10-40 ms
per inference; the ingestion worker is a `docker run --rm` per systemd tick, so
it would pay the model load on every run and never amortise it. The task here
is a closed set of intents over banking vocabulary in two languages, which is
where lexical features are strong. What produces the context sensitivity is not
the encoder but where it is applied: every candidate is classified from a
window bounded by the sentence *and* by its neighbouring candidates, so
"Commissione di 2 EUR sul bonifico di 50 EUR" gives each amount only the words
that qualify it. Trailing context is weighted well below leading context.

Measured (see Performance below): ~230 KB resident, 225 us to train the
classifiers and 205 us to interpret a realistic notification in steady state,
against 1.5 us for the deterministic parser alone. No model file, no download,
no native dependency. Do not quote figures here — they belong in the benchmark
results, which are the ones that get re-run.

The encoder sits behind its own seam (NGramFeatures -> NGramVectorizer ->
SparseVector -> PrototypeClassifier). Introducing an ONNX sentence encoder
later is one class and changes nothing above it. Do not spread the encoder's
representation beyond that seam.

Out-of-vocabulary features are dropped rather than kept at a default weight:
they can only contribute zero to a similarity, so keeping them would inflate
the query's norm and depress every score in proportion to how much unrelated
prose surrounded the candidate.

## Confidence

PaymentNotification carries a NotificationConfidence (overall plus per-field:
kind, amount, counterparty, reference), all in [0, 1]. Its default is
`Certain`, so a notification built the old way — and the token path — behaves
exactly as before. Every threshold is configurable
(SemanticParsingOptions, ReconciliationOptions); none is a literal at a call
site.

Every failure mode must cost a manual confirmation rather than a wrong one. A
classification has to be confident before it may block a match, and a message
naming a specific payment by token is never silently dropped.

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

bench/StoCash.Benchmarks (BenchmarkDotNet) covers the reconciliation path:
parsing a notification, matching it against a SQLite database by candidate
count, and the cost a worker tick pays before it does any work. It sits outside
tests/ on purpose — tests/ mirrors src/ one-to-one, and a benchmark is not a
test of anything.

Two rules for it, both learned by getting them wrong:

- `-- --check` asserts every benchmark reaches the branch its name claims. A
  benchmark whose fixture stops producing an ambiguous match still reports a
  clean timing, of the wrong code, and nothing else would notice.
- The fixture clears the EF change tracker after seeding. Leaving it full made
  the token path appear to scale with the number of pending payments, because
  SaveChanges walks the tracker — a property of the fixture, not of the code.

Reconciliation is not repeatable (settling a payment twice measures
AlreadyPaid), so those benchmarks run one invocation per iteration and rebuild
between them. That is noisy by construction: report medians, and treat the
allocation figures — which are deterministic — as the sturdier signal.

Results live in README.md under Performance -> Benchmarks, and are expected to
be re-run and updated when that path changes. Do not restate them anywhere
else; two copies of a number drift.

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
generic *is* worth avoiding it is for a different reason — see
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

---

# Mobile app

src/StoCash.Mobile is a .NET MAUI app for iOS and Android, with
src/StoCash.Mobile.Client holding the typed API client it talks through. It
reuses StoCash.Domain for the enums it displays and nothing else from the
backend: a phone has no business referencing EF Core.

Fixed constraints, all deliberate:

- No XAML, and no XML of any kind. Views are C# markup. Android permissions
  are assembly attributes rather than an AndroidManifest, and
  `EnableDefaultXamlItems` is off so the rule is structural rather than a
  habit. The one exception is Platforms/iOS/Info.plist, which the OS reads
  before any managed code runs.
- No Shell, but no custom navigation either. Sections are a TabbedPage of
  NavigationPages — `UITabBarController` holding `UINavigationController`s.
  Shell is the superstructure (its own router, its own rendering);
  NavigationPage and TabbedPage are thin wrappers over the platform's real
  controllers, which is a different thing and the one to prefer.

  This replaced a hand-written Navigator + NavigationHost + SectionBar, about
  490 lines that reimplemented a navigation controller — including a large
  title faded against scroll offset. Everything it did the platform already
  does, and what it could not do at all is the part people notice: the
  interactive swipe-back gesture, the title shrinking into the bar, the
  translucent bar materials.

  TabbedPage's known cost is that it constructs every tab at startup. Screen
  defers building its content to first appearance, which is what removes it.
- Native AOT on iOS (`PublishAot`); Android publishes trimmed with a profiled
  Mono AOT instead, since ILC does not target it.
- Italian and English, from the same key set the web console uses. See
  Ui/Localization/Strings.

## Running it

`scripts/mobile.sh {ios|android} [device] [--logs] [--release]` builds,
installs and launches, booting a simulator or emulator first if none is
running. The VS Code tasks and the two `maui` launch configurations call the
same script rather than restating the commands, so a bare terminal and the
editor cannot drift apart.

## Layout and performance

.NET MAUI's performance guidance is followed literally, and it is narrower
than "prefer Grid": the rules that matter are don't wrap a single child,
don't rebuild a Grid out of stacked layouts, and reduce element count.

- A form is one Grid, a row per line — Forms.Page. A stack of label/field
  stacks is the exact shape the guidance names as wasteful, and it was how
  every form here was written first.
- Spacing is margins, never filler views. A spacer is an element the layout
  pass measures and arranges in order to draw nothing.
- Nothing wraps a single child. The navigation host puts each screen straight
  into its own middle row rather than into a ContentView slot.
- A DataTemplate is worth more than a screen is: it is instantiated per
  visible cell and again on every recycle. PaymentRow and the sources row are
  each one Grid with no nested layout.
- A VerticalStackLayout holding a genuine one-dimensional list stays a
  VerticalStackLayout. Converting those to Grid removes nothing and reads
  worse.

Every binding is a compiled binding (the `static` lambda overload of
SetBinding). String binding paths are reflection and must not appear.

## Large titles

iOS large titles, without a UINavigationController to provide them. The large
title is part of the scrolling content — the first row of Forms.Page, or the
CollectionView's Header — and the compact title in the chrome starts at zero
opacity and is faded in by NavigationHost as the screen scrolls past
Titles.CollapseStart.

Doing it the other way round, with the title in the header and its height
driven by scroll offset, would re-run layout for the whole screen on every
scroll event. Here scrolling moves the large title because it moves the
content, and the only thing the handover changes is one opacity, which
repaints a layer without measuring anything.

The bars take the page's own background, not a tint of their own — with the
title in the content, a differently-coloured strip above it reads as a gap
rather than as chrome. What separates them is a hairline, and the one under the
header fades in with the compact title, for the same reason and off the same
number. The status bar, header, section bar and both safe areas all read
NavigationHost.Chrome, so they cannot drift apart.

A screen with nothing scrollable in it gets no handover events, so its compact
title is shown outright. NavigationHost finds what scrolls by walking the view
by type, before handlers exist and therefore before there is a visual tree to
walk; a horizontally scrolling row of filters is skipped deliberately.

## Composition

MauiProgram registers every type with an explicit factory lambda that names
its dependencies. Type-based registration makes the container find the
constructor by reflection, which costs startup time and gives ILC something
it cannot follow. Writing `new` out also lets the compiler check the graph:
both launch crashes this app has had were an unresolvable constructor in a
build that succeeded.

`Func<T>` is registered explicitly. Microsoft.Extensions.DependencyInjection
does not synthesise it — that is an Autofac feature — and a constructor
asking for one otherwise fails only at runtime.

## Size

Release builds trim (`TrimMode=full`) and drop exception resource strings.
`InvariantGlobalization` is deliberately not set: the UI language comes from
CultureInfo.CurrentUICulture, which under invariant mode reports the
invariant culture on every device and would pin every user to Italian.


# Docker

The application must be containerizable.

Two images are produced from one Dockerfile via build targets, so they cannot
drift apart in dependency versions:

- `stocash` (target `api`) — the resident HTTP service, on the aspnet base
  image;
- `stocash-worker` (target `worker`) — the one-shot ingestion job, on the
  smaller runtime base image (it serves no HTTP and is started on every tick).

```bash
docker build --target api    -t stocash:latest        .
docker build --target worker -t stocash-worker:latest .
```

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
subject does not:

    src/StoCash.Domain          → tests/StoCash.Domain.Tests
    src/StoCash.Infrastructure  → tests/StoCash.Infrastructure.Tests
    src/StoCash.Application     → tests/StoCash.Application.Tests
    src/StoCash.Email           → tests/StoCash.Email.Tests
    src/StoCash.Api             → tests/StoCash.Api.Tests
    src/StoCash                 → tests/StoCash.Tests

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

# Development strategy

Build a vertical slice first.

First implementation:

Create Payment
→ secure token
→ SQLite
→ simulated email
→ parser
→ reconciliation
→ Pending → Paid

The vertical slice above is validated. Real email infrastructure (generic
IMAP/SMTP adapter) is now being implemented on top of it, without changing
the reconciliation layer.

---

# Code style

These rules are mechanical and non-negotiable. They are enforced by
.editorconfig plus `EnforceCodeStyleInBuild`, so a violation fails the build
rather than waiting for review.

## Formatting

- Indentation is **tabs**, width 4. Never spaces.
- Maximum line width is **100 columns** (a tab counts as 4).
- File-scoped namespaces. Usings outside the namespace.
- LF line endings, UTF-8, final newline, no trailing whitespace.

CSharpier is the formatter and reads these settings from .editorconfig:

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