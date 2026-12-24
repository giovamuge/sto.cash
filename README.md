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

Each connected mailbox gets its own address on the ingest domain, derived
from the mailbox id — nothing is created per customer. The domain's MX can be
Cloudflare Email Routing (free): one catch-all rule hands every message to a
small Email Worker that pushes it to StoCash with the address it was actually
delivered to, signed ([`deploy/cloudflare`](deploy/cloudflare/)). That address
is what says whose the message is.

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
- **Reading the message** — a small local language model (no API, no GPU, no
  model download) works out what the mail *says*: whether it is an incoming
  transfer, a debit, a refund, a fee, a rejection or just a balance notice,
  and which of the numbers in it is the transaction rather than the balance or
  the commission. It generalizes across wording, so "Hai ricevuto un bonifico
  di 25,00 EUR", "Accredito ricevuto: EUR 25,00" and "Bonifico in entrata:
  25,00 EUR" are one event and no bank needs a pattern of its own. See
  [Reading notifications](#reading-notifications).
- **IBAN fallback** — if you recorded an expected payer IBAN, a tokenless
  notification can still match it.
- **Amount, date, counterparty and a mistyped reference** — within a
  configurable window, every signal the notification carries is scored together
  and the best candidate wins only if it is clearly ahead.

A tokenless notification auto-confirms **only** when one candidate is clearly
ahead of the rest, and only within one account. Otherwise every candidate is
flagged `NeedsReview` for you to confirm by hand rather than guessed at. A
notification from a sender no configured source claims is never matched against
anyone's payments at all, and a message the parser reads as a rejection, a
debit or a fee never settles a payment however well its amount fits.

Reconciliation is idempotent throughout: the same notification processed twice
never double-pays, never duplicates, and never fires a callback twice.

---

## Reading notifications

Regexes find things that have a shape — amounts, IBANs, dates, tokens. They
cannot tell you *which* of four amounts in a mail is the transfer, or that
"disposto" this time means money arriving. StoCash splits the two jobs:

| Deterministic | Interpreted |
|---|---|
| Where the amounts, dates, IBANs and identifiers are | Which amount is the transaction, and which is the balance or the fee |
| Both number conventions (`1.250,00` / `1,250.00`), symbols and ISO codes | Whether the mail is a credit, debit, refund, fee, rejection or balance notice |
| Configured per-bank labels and extraction templates | Whether a labelled field landed on the wrong number after all |
| The counterparty cue (`Ordinante:`, `disposto da`) | Which side of the movement that counterparty is on |

The interpretation is a **nearest-prototype classifier over character and word
n-grams**, fitted at start-up on a corpus of real Italian and English phrasings
that lives in the repository. Adding a bank's wording is adding a line to a
list — it improves every source at once, instead of adding another per-bank
pattern.

**Why not MiniLM / E5-small / BGE-small.** They were the obvious candidates and
they lose here on the numbers that matter for this deployment. A quantised
`e5-small` is ~33 MB of weights plus ONNX Runtime's native library, ~150–250 MB
resident, and 10–40 ms per inference on a shared vCPU — and the ingestion
worker is a `docker run --rm` per systemd tick, so it pays the model load on
*every* run and never amortises it. The classification here is a closed set of
a dozen intents over banking vocabulary in two languages, which is exactly
where lexical features are strong. What actually delivers the context
sensitivity is not the encoder but *where* it is applied: each number is
classified from a window bounded by the sentence and by its neighbouring
amounts, so `Commissione di 2 EUR sul bonifico di 50 EUR` gives each amount
only the words that qualify it.

The encoder sits behind its own seam (`NGramVectorizer` → `SparseVector` →
`PrototypeClassifier`). Swapping in an ONNX sentence encoder later is one
class, and changes nothing above it.

No model file, no download, no native dependency, no network. It runs anywhere
the rest of the application runs, and the model itself is ~230 KB resident. What
it costs per message is measured rather than asserted — see
[Benchmarks](#benchmarks).

**Confidence and what it gates.** Every parse reports an overall confidence and
per-field confidences. Reconciliation reads them to choose between settling the
payment, flagging it `NeedsReview` for a person, and doing nothing at all. All
thresholds are configuration ([`Reconciliation`](#core) and
`Parsing:Semantic`), and every failure mode is arranged to cost a manual
confirmation rather than a wrong one: a kind has to be *confidently* wrong
before it may block a match, and a message naming a specific payment by token
is never silently dropped.

**What it still can't do.** It generalises across phrasing and morphology, not
across vocabulary it has never seen — a bank inventing a word for "accredito"
needs that word added to the corpus. An amount with no currency marker anywhere
near it is not recognised as an amount. Scanned PDF receipts have no text layer
and are not read (no OCR). And an ambiguous notification is still a question
for a human, by design.

## Privacy model

One invariant, and everything else follows from it:

> **StoCash only ever reads a mailbox its operator owns.**

Self-hosting, the operator is you: it is your mailbox, your credentials, your
disk. Hosted, the operator is StoCash — and by default it has no access to your
mailbox at all, only to the messages your own filter chose to forward.

**One opt-in exception: connecting Gmail directly.** If you would rather not
set up a filter, you can grant StoCash **read-only** access to your Gmail on
Google's own consent screen (`gmail.readonly`, through the Gmail API). No
password is ever typed into StoCash. The grant is kept only as AES-256-GCM
ciphertext under a key that lives in the environment
(`Security__EncryptionKey`), never logged and never returned. Google is asked
only for mail from your banks that also contains their keywords ("bonifico",
"accredito"), received after you connected — nothing from before is read.
Disconnect here, or revoke access from your Google account, and reading stops;
a revoked grant disconnects the mailbox rather than being retried.

What is stored:

| Stored | Not stored |
|---|---|
| Amount, currency, provider name | Raw email bodies |
| Payment token | Attachments |
| Payer IBAN (only if you opt in) | Message contents beyond the extracted fields |
| Payer email (only if you ask for reminders) | The content of the reminders sent |
| Gmail read-only grant, encrypted (only if you connect directly) | Any password for your mailbox |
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

**Authentication is two indexed lookups and, now and then, a write.**
Credentials are opaque random tokens verified by a SHA-256 and a unique-index
hit, not a slow KDF — the same reason Stripe and GitHub can afford to check a
long-lived key on every request. Session and API-key prefixes route the lookup
to one table instead of probing both. The owner is then read with a second
lookup, and the session's deadline or the key's last use is written only once it
has moved by the five-minute `Auth:LastUsedResolution`, so a busy client does
not turn every request into a write. [Benchmarks](#benchmarks) has what each
costs.

**SQLite in WAL mode**, so the API serving a request and the worker writing a
reconciliation do not contend for the file.

Allocation discipline is applied where it is measurable and skipped where it is
not: token generation builds into a stack buffer, strategy registries are
`FrozenDictionary`, regexes are `[GeneratedRegex]` compiled at build time. There
is no attempt at zero-allocation code elsewhere — see
[CLAUDE.md](CLAUDE.md#performance) for the rule.

### Benchmarks

`bench/StoCash.Benchmarks` (BenchmarkDotNet) measures what the service does per
message and per request: reading a notification, matching it, the whole
ingestion pipeline by number of tenants, the relay's intake, authentication, the
payer page, JSON.

```bash
# the branches each benchmark claims to measure are the branches it reaches
dotnet run -c Release --project bench/StoCash.Benchmarks -- --check

dotnet run -c Release --project bench/StoCash.Benchmarks -- --filter '*'
dotnet run -c Release --project bench/StoCash.Benchmarks -- --filter '*Ingestion*' --exporters json
dotnet run -c Release --project bench/StoCash.Benchmarks -- --cold
```

**Baseline.** Taken on the code at the end of Phase 0 of the architecture
refactor (`36188b2`): the figures later phases are measured against. Apple M5
(10 cores, 16 GB), macOS 26.7, .NET 10.0.14, BenchmarkDotNet 0.15.8, Release.
Every figure is a **median** and the bytes allocated per operation. SQLite is in
memory, except authentication, which runs on a file in WAL mode because its cost
is round trips. The machine was shared with other work while these ran (load
average 3–5 on 10 cores), so times carry noise of tens of percent: what carries
over is the shape, not the absolute numbers. Allocations repeat within a few
percent and are the sturdier signal. They are expected to be re-run and updated
here whenever the path they measure changes.

**Reading one notification.** The deterministic parser is the baseline, so the
ratio is the price of understanding the message rather than pattern-matching
it.

| | Median | Allocated | vs deterministic |
|---|---:|---:|---:|
| deterministic only, realistic body | 1.5 µs | 3.4 KB | 1.0× |
| hybrid, one-line body | 18.2 µs | 17.0 KB | 12× |
| hybrid, HTML body | 40.2 µs | 28.0 KB | 27× |
| hybrid, realistic body (~1 KB, mostly boilerplate) | 215 µs | 103.0 KB | 147× |
| hybrid, body + PDF contabile text | 241 µs | 128.2 KB | 165× |

Two orders of magnitude, on an operation that runs a handful of times per poll
cycle. The absolute number is what matters here, and 215 µs is not a budget
anyone has to plan around.

**Matching one notification**, against SQLite, by how many pending payments of
that account share the notification's amount:

| Pending | token match | tokenless, ranked | tokenless, ambiguous |
|---:|---:|---:|---:|
| 1 | ~0.4 ms · 25.6 KB | ~0.35 ms · 39.1 KB | ~0.35 ms · 39.0 KB |
| 10 | ~0.28 ms · 25.3 KB | ~0.41 ms · 84.5 KB | ~0.60 ms · 157.6 KB |
| 100 | ~0.24 ms · 25.1 KB | ~0.69 ms · 530.5 KB | ~1.6 ms · 1.3 MB |

The token path is flat in both time and allocation — it is an indexed lookup of
a globally unique value, and about 25 KB at one pending payment and at a hundred
is the evidence. The tokenless path grows with the candidates it has to rank,
which is the cost of working without a token; ambiguity is the expensive
corner, because every candidate is then written back as `NeedsReview`.

**Ranking, with every signal live.** The table above ranks payments that carry
no IBAN against a notification with no causale, so most of the scorer is
skipped. `ScorerBenchmarks` gives candidates an IBAN and a payer name and the
notification an IBAN, causale, payer and date, ending in a single winner.
The scorer is internal, so it is driven through `ReconciliationService`, database
included. The notification's causale and counterparty used to be reduced again
for every candidate; `PreparedNotification` does it once. Short job, same
machine at load average 10 (times unreadable: the one-candidate case, which
never reaches the scorer, moved by 25% between runs), allocations repeat:

| Candidates | before | after |
|---:|---:|---:|
| 1 (no scoring) | 43.68 KB | 43.8 KB |
| 10 | 92.99 KB | 87.2–87.7 KB (−6%) |
| 100 | 572.09 KB | 507.16 KB (−11%) |

Kept on the allocation figure alone: about 0.65 KB less per candidate, no
measurable time difference above the noise.

**The whole pipeline, by tenants.** `EmailIngestionPipeline.ProcessAsync` as the
worker runs it — attribution, source match, template load, parse, reconcile,
settle, inbox record — for a message already in memory, on **one DbContext for
the whole batch**. A tenant is a connected mailbox with one bank on it; every
message settles one pending payment. Fetching the message (IMAP, the Gmail API,
the relay), decoding its MIME and reading its PDFs are not in these figures.

| Tenants | a single message | each of a batch of 50 | scope load (per tick) |
|---:|---:|---:|---:|
| 1 | 1.72 ms · 216.5 KB | 0.53 ms · 423 KB | 0.14 ms · 11 KB |
| 100 | 1.70 ms · 958 KB | 0.79 ms · 1.1 MB | 0.43 ms · 340 KB |
| 1000 | 3.57 ms · 7.5 MB | 3.30 ms · 7.7 MB | 3.03 ms · 3.2 MB |

With one tenant a message costs about half a millisecond all in, of which
parsing and matching — the two tables above — are most. With a thousand it
costs six times the time and about nineteen times the allocation, which a
per-message cost should not do. It follows the change tracker: the scope load
tracks two entities per tenant, each processed message adds its payment and its
inbox entry, and every `SaveChanges` walks all of them. The first message on a
context also pays about a millisecond that later ones do not (1.7 ms alone,
0.53 ms each when fifty share it). The scope load itself reads every mailbox and
source of every tenant on every tick, whatever arrived, so it is proportional to
tenants and not to mail.

**Authentication.** Two indexed lookups — the session or key by its digest, then
its user — each on its own pooled connection, and an `UPDATE` only when the
stored deadline (session) or last use (key) has moved by the five-minute
`Auth:LastUsedResolution`.

| | Median | Allocated |
|---|---:|---:|
| session token (two lookups) | 9.0 µs | 5.5 KB |
| session token, deadline slides (adds an `UPDATE`) | 40.9 µs | 8.9 KB |
| API key (two lookups) | 8.9 µs | 5.4 KB |
| API key, last use recorded (adds an `UPDATE`) | 41.6 µs | 9.2 KB |

Two changes were tried and dropped because they did not measure as faster:
reading the session and its user in one `JOIN` (10.2 µs · 6.5 KB against
9.3 µs · 5.5 KB, the longer statement costing more than the saved round trip)
and `Foreign Keys=True` in the connection string in place of the per-open
`PRAGMA` (9.31 µs against 9.33 µs, slightly more allocation).

The read-only case is a busy client's steady state; the writing case is what
the first request after each five minutes pays. The hash is not where the time
goes: the round trips are, which is why this one is measured on a file.

**Relay intake and PDFs.** What `POST /inbound/email` does before it parses a
word: buffer the body while hashing it, verify the signature over the digest,
load the MIME.

| Message | buffer + SHA-256 | `Verify` | `MimeMessage.LoadAsync` | all three |
|---:|---:|---:|---:|---:|
| 0.1 MB | 42.1 µs · 192.7 KB | 0.45 µs · 784 B | 31.3 µs · 123.0 KB | 73.2 µs · 316.4 KB |
| 1 MB | 468 µs · 1.9 MB | 0.45 µs · 784 B | 248 µs · 1.0 MB | 664 µs · 3.0 MB |
| 25 MB | 12.2 ms · 63.9 MB | 0.45 µs · 784 B | 7.78 ms · 24.8 MB | 19.4 ms · 88.8 MB |

The relay and the Gmail receiver load the MIME with `persistent: true`, since
the stream is an in-memory buffer that outlives the parse: the entities read in
place instead of each copying its slice. Same machine, short job, `LoadAsync`
alone:

| Message | default | `persistent: true` |
|---:|---:|---:|
| 0.1 MB | 33.4 µs · 123.0 KB | 22.7 µs · 22.8 KB |
| 1 MB | 258 µs · 1036 KB | 146 µs · 38.2 KB |
| 25 MB | 7.93 ms · 24.8 MB | 3.35 ms · 450 KB |

The "all three" column above predates this change; the MIME share of it falls
by the same amount.

At the relay's 25 MB ceiling a request allocates 3.6× its size. The endpoint
checks that its headers are present and fresh before reading the body, but only
the HMAC over the body can prove it genuine, so a caller without the secret
still gets the first column: 12 ms and 64 MB per request, bounded by the
endpoint's concurrency limit (eight at a time by default). Only a signed
message reaches the MIME load.

| | Median | Allocated |
|---|---:|---:|
| `PdfTextExtractor`, one-page contabile | 33.4 µs | 158.8 KB |
| `PdfAttachmentText`: find the part, decode, extract | 33.5 µs | 160.4 KB |

The PDF is hand-built with a text layer and no fonts or images, so these are a
floor; a bank's own contabile will cost more.

**Inbox key.** The key that recognises a stored message again is a SHA-256
over sender, subject, time and body, fed to `IncrementalHash` in 4 KB chunks
instead of one interpolated string and its UTF-8 copy (same digest, checked by
the benchmark's setup). Short job:

| Body | string + array | incremental |
|---:|---:|---:|
| 5 000 chars | 8.8 µs · 15.6 KB | 2.3 µs · 520 B |
| 1 000 000 chars | 892 µs · 3.0 MB | 895 µs · 520 B |

The time is a wash at a megabyte, where hashing dominates; the allocation is
what goes, and a hostile body no longer puts three megabytes on the large
object heap per message.

**HTML, realistic and hostile.** Flattening alone and the whole
`SemanticEmailParser.Parse`, on a notification of the size a marketing-heavy
bank sends and on markup chosen to make the old patterns quadratic.

| Input | `ToPlainText` | `Parse` |
|---|---:|---:|
| realistic notification, 100 KB | 234 µs · 937 KB | 2.93 ms · 3.7 MB |
| 10 000 unclosed `<style>`, 70 KB | 334 µs · 157 KB | 364 µs · 171 KB |
| 100 000 `<` and no `>`, 100 KB | 1.90 ms · 782 KB | 2.32 ms · 1.5 MB |

The realistic notification's 3 ms is the semantic pass reading 100 KB of
boilerplate, not the flattening. The hostile inputs cost what their length costs.
Before Phase 0 the first of them did not finish in two seconds, and `--check`
fails if it stops finishing in that time again.

**Parsing with a source's labels and templates.** The message is worded so that
no generic pattern reads it and only the second of two templates does.

| | Median | Allocated |
|---|---:|---:|
| generic patterns only (no source) | 0.56 µs | 1.6 KB |
| source labels + two templates | 3.2 µs | 4.0 KB |
| hybrid, source labels + two templates | 52.8 µs | 47.5 KB |
| compile both templates (done per message) | 0.21 µs | 440 B |
| one label regex, cached | 0.54 µs | 448 B |
| one label regex, first sight (built on the call) | 904 µs | 1.1 MB |

Once its patterns exist, configuration costs a few microseconds. The first time
a process meets a label it builds a non-backtracking regex, about a millisecond
and a megabyte each. A long-running API pays that once per label; a worker that
starts fresh on every tick pays it again every tick, for each label it tries.

**The payer page.** `GET /pay/{token}` below the HTTP layer: normalize the token
as typed, find the payment, resolve the account to pay into, build the minimal
public response, on a fresh DbContext as a request gets.

| | Median | Allocated |
|---|---:|---:|
| payment, then the owner's default account | 39.5 µs | 56.8 KB |
| payment, then the account it names | 40.0 µs | 58.1 KB |
| unknown token: the payment lookup alone | 24.9 µs | 44.1 KB |

**JSON.** A page of 100 payment responses, reflection-based
`System.Text.Json` as the API runs it (web defaults, `JsonStringEnumConverter`)
against a source-generated `JsonSerializerContext` defined in the benchmark
project only. Both write the same 48 KB, byte for byte. The API now registers
its own context (`StoCashJsonContext`, every type in `StoCash.Api.Contracts`
plus the arrays the list routes return) ahead of the reflection resolver, for
the allocation and trim/AOT reasons below, not for speed.

| | Median | Allocated |
|---|---:|---:|
| reflection + `JsonStringEnumConverter` (as the API) | 23.7 µs | 312 B |
| source-generated `JsonSerializerContext` | 26.4 µs | 0 B |

Source generation is not faster here: it is about a tenth slower, and what it
removes is 312 B per call and the trim and AOT warnings. A throwaway probe with
the generator's serialization fast path, and with enums as numbers, measured the
same, so this is not a configuration artefact.

The Request Delegate Generator is on for `StoCash.Api` (endpoint delegates are
built at compile time rather than on the first request). It was not measured
separately: the benchmarks cover no routing path, so no figure is claimed.

**What a worker tick pays.** The worker is `docker run --rm` from a systemd
timer, so it amortises nothing across runs:

| | Steady state | Cold process |
|---|---:|---:|
| train the classifiers | 229 µs | 8.9 ms |
| train + first notification | 510 µs | 29.9 ms |

The gap is JIT, not model building — which is why both are reported. Steady
state comes from BenchmarkDotNet; the cold column is the median of 12 fresh
processes (`-- --cold`), because a harness that warms up cannot measure a
process that never gets to.

Caveats worth knowing before quoting any of this. Settling a payment is not
repeatable — the second call takes the `AlreadyPaid` path — so the matching,
ingestion and scope-load benchmarks run one invocation per iteration and
rebuild their fixture between them. That is the correct measurement and a noisy
one, and it interacts with the JIT: with one call per iteration a method is
promoted to optimized code only slowly, so those jobs start call counting at
once and warm up for dozens of iterations (`bench/CLAUDE.md` has the detail).
The figures are the settled, optimized-code ones — what a long-running API
pays — and the cold row above is the other end. A file-backed database on a
real VPS adds its own I/O to everything measured here on SQLite in memory.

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
| `Ingest__Domain` | — | Cloud only. Catch-all domain that receives forwarded notifications, e.g. `in.sto.cash`. |
| `Ingest__ServerKey` | — | Cloud only, **secret**. Key every per-mailbox ingest address is derived from. |
| `Ingest__ForwardingConfirmationTimeout` | `01:00:00` | After this, a mailbox still waiting on Google's confirmation is reported as probably blocked. |
| `Payments__Expiration` | `30.00:00:00` | How long a request with no due date stays payable and matchable. |
| `Payments__FallbackMatchWindow` | `30.00:00:00` | How far back a payment stays a tokenless candidate. A payment with a due date stays one until it expires. |
| `Payments__OverdueGrace` | `30.00:00:00` | How long past its due date a request stays payable. |
| `Security__EncryptionKey` | — | **Secret.** Base64 of 32 random bytes (`openssl rand -base64 32`). Encrypts the Gmail grants of directly connected inboxes; unset disables direct connection. |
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
[Callbacks](#callbacks).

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
| `Email__Resend__Enabled` | `false` — when `true`, Resend's HTTP API sends instead of SMTP |
| `Email__Resend__ApiKey` / `FromAddress` | — (the sender must be on a domain verified in Resend) |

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

### Bank feed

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
money. Register an application in Enable Banking's control panel, upload the
public half of an RSA key, and register `{OAuth__RedirectBaseUrl}/banks/callback`
as its redirect URL. In restricted mode it reads the accounts you link to it
yourself, which is what a self-hosted instance needs. `Security__EncryptionKey`
is required too: the session that reads an account is kept only encrypted.

The owner connects an account from the console; `stocash-worker bank-sync`
reads each one at most every `MinSyncInterval`, offers every booked credit to
the same reconciliation as an email, and keeps nothing else of the account's
history. A consent that ends (its date, or revoked at the bank) disconnects the
account instead of being retried; the owner reconnects it.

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

---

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
and limits: [docs/PRODUCT.md](docs/PRODUCT.md) §5.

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

223 requests, 359 assertions. Run the API for it with:

```bash
ASPNETCORE_ENVIRONMENT=Development Deployment__Mode=Cloud \
  Ingest__RelaySecret=development-only-relay-secret-not-a-secret \
  RateLimits__AuthPerMinute=1000 \
  dotnet run --project src/StoCash --launch-profile http
```

The dev-only folders need Development; the relay and connected-mailbox
folders describe Cloud mode and sign with the development relay secret (a
`.env` value overrides `appsettings.Development.json`, so set it here); the
suite signs in more often than the default ten a minute allow.

### The whole product, live

```bash
scripts/live.sh
```

Starts the API on a throwaway database, runs the collection above against it,
then drives a browser through a production build of the console: sign up, add
an account, request money, see the payer page turn paid on the bank's email,
connect a (pretend) bank, and let the worker read its ledger. Two more
journeys cover a public code with a reversal and a doubtful transfer, and a
recurring request with the emails about it. No `.env` is read; what the worker
would mail goes to a pretend mail server. It needs `npx playwright install chromium`
once, and takes under a minute. `scripts/check.sh --full` includes it.

`integrations/live.sh` does the same for the shop plugins: a real WooCommerce
and a real pretix, in throwaway containers, each placing two orders and being
told by the worker that one was paid. The first run downloads their images.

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
  StoCash.Banking         Enable Banking adapter (read-only bank feed)
  StoCash.Email           IMAP / SMTP / parsing / mailbox-filter adapters
  StoCash.Application     use cases, ports (Abstractions/), messaging contracts
  StoCash.Infrastructure  EF Core, DbContext, migrations, identity stores
  StoCash.Domain          entities and invariants — no dependencies at all

tests/                    mirrors src/ one-to-one
bench/                    BenchmarkDotNet, over the reconciliation path
deploy/                   systemd units, install script, operations guide
```

```
StoCash ─┬─ Api ── Email ─┬─ Application ── Infrastructure ── Domain
         ├─ Identity ─────┤
         └─ Banking ──────┘
```

Nothing may reference back up the chain. Ports live in
`StoCash.Application/Abstractions/`; their adapters live in `StoCash.Email`,
`StoCash.Identity` and `StoCash.Banking`, so interfaces and implementations never share a folder.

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
| `stocash-worker` | one run, then exits | systemd timer (5 min) → `docker run --rm` |
| `stocash-worker collect` | one run, then exits | systemd timer (hourly) → `docker run --rm` |
| `stocash-worker bank-sync` | one run, then exits | systemd timer (hourly; each account at most every 6 h) → `docker run --rm` |

The hourly `collect` run also does the housekeeping: pending requests past their
deadline become Expired (without waiting for a notification to reach them — and
money the bank sent before the deadline still settles them), and expired
sessions, sign-in attempts and verification links are removed.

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

### The whole flow without inbound mail

Real forwarded mail needs the Cloudflare tunnel
([deploy/cloudflare/README.md](deploy/cloudflare/README.md), "Local
development"). Without it, launch **Full stack (API + Web)** and:

1. **Probe.** `Development:ProbeLoopback` (on in `appsettings.Development.json`)
   plays your forwarding filter locally: "Send the test email" hands the probe
   to the real pipeline on the mailbox's ingest address, and the mailbox
   connects. Every other email (verification link, password reset) still goes
   out through SMTP or Resend.
2. **Google's confirmation** (optional — the step can be skipped):
   `scripts/dev-mail.sh google <ingest-address>`.
3. **A bank notification:**
   `scripts/dev-mail.sh notify <ingest-address> <bank-sender> 25,00 [PAYX…]` —
   the sender must match a bank set up for detection on that mailbox; with
   the payment's token it settles that payment, without one it goes through
   the multi-signal match.

Both go through `POST /dev/email/simulate`, the same pipeline as
`/inbound/email`. **API + email tunnel** turns the loopback off, so the probe
then has to make the real round trip.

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

---

## Project status

**Working:** payment creation and tokens · deterministic parsing (body,
subject, HTML, PDF attachments) · local semantic reading of notifications with
per-field confidence · token reconciliation · multi-signal tokenless matching
(IBAN, amount, date, counterparty, degraded reference) · manual review ·
per-account scoping · per-mailbox ingest addressing · IMAP ingestion with
checkpointing · Gmail and Sieve
filter generation · notification-source onboarding and OTP verification ·
sessions, API keys, email verification, Google and GitHub sign-in · Docker and
systemd deployment.

**Not implemented:** real payment-provider integrations · Apple sign-in ·
SPF/DKIM/DMARC checks · LLM-based parsing · OCR for scanned receipts ·
recurring and split payments · payment pots.

**Known limitations:** a notification delivered to no live ingest address is
discarded before it is parsed, so a customer whose forwarding filter points at
the wrong destination sees nothing happen and no error. A tokenless
notification that matches no pending payment is logged and dropped, and
`PaymentCandidateResolver` only produces candidates where the payer IBAN
matches, or the amount and currency match exactly — so a transfer that arrives
a cent off, from a payer whose IBAN was never recorded, has no candidates at
all. Recording the expected payer IBAN, or using a distinctive amount, is what
makes the tokenless path work. The classifier generalises across phrasing, not across
unseen vocabulary. An amount written with no currency marker is not recognised.
Native AOT is not enabled — EF Core and MailKit are not ready for it.

Recurring payments split between people (rent, bills, shared subscriptions) and
pooled payments are designed and next up.

## Integrations

Google Forms (Apps Script), n8n, WooCommerce and pretix: see
[integrations/README.md](integrations/README.md).

## Frontend

A separate service under [`web/`](web/README.md) — Next.js, its own container,
its own lifecycle. The browser never holds the session token and never contacts
the API directly; see that README for why, and for the one API shape the
frontend has to adapt around.

## License

sto.cash is source-available under the [Functional Source License 1.1, ALv2
Future License](LICENSE.md). You may use, modify and self-host it for any
purpose, including inside your business, except offering it to others as a
competing commercial service. Each version becomes Apache 2.0 two years after
its release. Product direction and editions: [docs/PRODUCT.md](docs/PRODUCT.md).
