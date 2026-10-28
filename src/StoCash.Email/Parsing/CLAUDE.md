# Parsing

Loaded when working on parsing. The root CLAUDE.md keeps the rules that bind
everything: deterministic, no LLM, a parser never decides Paid.

Each source can optionally override where its own notifications carry the
amount/IBAN (AmountLabel/IbanLabel, e.g. Fineco's real notifications use
"Importo:", not the built-in "Amount:"/"Importo:" DeterministicEmailParser
already tries for everyone) — set at creation, per source, so each person
configures their own bank's wording without a code change. Left unset for
providers the built-in generic extraction already covers (the intent of
"except for specific services... handled by the service itself"). The
caller resolves which source a message's sender matches
(NotificationSource.MatchesSender), fetches that source's
ExtractionTemplates, and passes both into IEmailParser.Parse; the parser
itself stays DB-free. The dev /email/simulate endpoint does not repeat any of
that — it hands the message to EmailIngestionPipeline, the same code the
poller runs, because a second copy of the attribution rules is how the two
would come to disagree.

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

Parsing is hybrid, split by what each half is actually good at. Both halves
run on every message and are merged by NotificationMerge:

- Deterministic (StoCash.Email/Parsing/Text/) finds everything with a shape:
  amounts in either convention (1.250,00 and 1,250.00) with a currency symbol
  or ISO code on either side, dates (numeric, ISO, spelled-out, with optional
  time), IBANs, transaction identifiers (TRN/CRO/...), the causale, the
  counterparty cue, and the payment token. HTML is flattened to text first
  (PlainTextExtractor) — block tags become newlines, because the line a number
  sits on is what bounds its context.
- Semantic (StoCash.Email/Parsing/Semantic/) decides what those values _mean_:
  which amount is the transaction rather than the balance or the commission,
  which date is the movement's, and what kind of event the message announces
  (TransactionKind: Credit/Debit/Refund/Fee/Rejected/BalanceUpdate/
  NotATransaction/Unknown).

DeterministicEmailParser is unchanged and still the authority on configured
labels and ExtractionTemplates: an explicit label is a user stating where their
bank puts things and nothing inferred may overrule it. The single exception is
the one thing a label cannot check about itself — when the interpretation
recognised the labelled number as a fee or a balance _and_ identified a
different number as the transaction, the interpretation wins ("Importo
commissioni" matches an "Importo" label perfectly).

## The semantic model

Nearest-prototype classification over character 4-grams, word unigrams and word
bigrams, TF-IDF weighted, cosine similarity, fitted at construction from
corpora that live in the repository (IntentPrototypes, AmountRolePrototypes,
DateRolePrototypes — Italian and English). Adding a bank's wording means adding
a line to one of those lists, and it improves every source at once. That is the
point: do not add a per-bank parser or a per-phrasing regex.

Deliberately _not_ a transformer (MiniLM / E5-small / BGE-small). Those need
ONNX Runtime plus a downloaded model file, ~150-250 MB resident and 10-40 ms
per inference; the ingestion worker is a `docker run --rm` per systemd tick, so
it would pay the model load on every run and never amortise it. The task here
is a closed set of intents over banking vocabulary in two languages, which is
where lexical features are strong. What produces the context sensitivity is not
the encoder but where it is applied: every candidate is classified from a
window bounded by the sentence _and_ by its neighbouring candidates, so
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

## AOT status of parsing and scoring

Generics are not an AOT hazard: a generic instantiated over types known at
compile time is exactly what ILC pre-generates. Where a generic _is_ worth
avoiding it is for a different reason — PrototypeClassifier reduces its labels
to dense indices so classifying never reaches for `EqualityComparer<T>`, and
halves its similarity work in the process.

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
