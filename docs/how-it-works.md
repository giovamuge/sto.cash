# How it works

How a notification becomes a paid request, what is kept, and how the code is laid out.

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
delivered to, signed ([`deploy/cloudflare`](../deploy/cloudflare/)). That address
is what says whose the message is.

Both paths end at the same parser; which one you use is
[`Deployment__Mode`](configuration.md#core). The filter is generated for you — **Gmail**
(importable XML) and **Sieve** (Dovecot, Fastmail, …), plus plain-text
instructions for anything else — chosen deliberately because none of them
require OAuth against your account.

If you are integrating StoCash from another service, register a callback URL
when you create the payment and StoCash will call it the moment the payment is
reconciled — see [Callbacks](api.md#callbacks).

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
[Benchmarks](performance.md#benchmarks).

**Confidence and what it gates.** Every parse reports an overall confidence and
per-field confidences. Reconciliation reads them to choose between settling the
payment, flagging it `NeedsReview` for a person, and doing nothing at all. All
thresholds are configuration ([`Reconciliation`](configuration.md#core) and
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
[deploy/README.md](../deploy/README.md) for exit codes, concurrency and failure
behaviour.

## Status and known limits

**Not implemented:** starting payments (sto.cash never does) · SPF, DKIM and
DMARC checks · OCR for scanned receipts · payments split between several
people.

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
