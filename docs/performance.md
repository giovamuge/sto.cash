# Performance

What the service costs to run, and the measurements behind it.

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
[CLAUDE.md](../CLAUDE.md#performance) for the rule.

## Benchmarks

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
