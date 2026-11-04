# Benchmarks

bench/StoCash.Benchmarks (BenchmarkDotNet) covers what the service does per
message and per request: parsing a notification (plain, HTML, hostile, with a
source's labels and templates), matching it against a SQLite database by
candidate count, the whole ingestion pipeline by tenants and batch size, the
relay's intake of a raw message, PDF text extraction, authentication, the
payer page's read path, JSON serialization, and the cost a worker tick pays
before it does any work. It sits outside tests/ on purpose — tests/ mirrors
src/ one-to-one, and a benchmark is not a test of anything.

Rules for it, all learned by getting them wrong:

- `-- --check` asserts every benchmark reaches the branch its name claims. A
  benchmark whose fixture stops producing an ambiguous match still reports a
  clean timing, of the wrong code, and nothing else would notice. A new
  benchmark group adds a `BenchmarkSanityCheck.<Group>.cs` partial with its
  own assertions; prove a hostile-input check can fail by running it once
  against the code it is meant to catch.
- The fixture clears the EF change tracker after seeding. Leaving it full made
  the token path appear to scale with the number of pending payments, because
  SaveChanges walks the tracker — a property of the fixture, not of the code.
  The exception is a benchmark about the tracker itself (ingestion): there the
  scope load stays tracked, because a worker tick starts that way.
- One DbContext per request where production has one. A context that lives
  across invocations answers from its identity map and measures nothing.
- Shared state that the code under test fills up is part of the fixture.
  EmailFieldMatcher stops caching label patterns at 512; a fixture that fills
  it before warming the labels it benchmarks makes every "cached" call build a
  pattern. Warm what the benchmark relies on first, and check it.
- The sanity check shares one process, so clocks and caches leak between
  cases the way BenchmarkDotNet's one-process-per-benchmark never lets them.
  Give a case that moves shared state its own fixture.

Reconciliation, ingestion and the scope load are not repeatable (settling a
payment twice measures AlreadyPaid), so they run one invocation per iteration
and rebuild between them (SingleInvocationJob). That is noisy by construction:
report medians, and treat the allocation figures — which are deterministic — as
the sturdier signal. It also means tiered JIT is in play, and with one call
per iteration it settles slowly: promotion waits on a 100 ms timer that
restarts whenever new code is jitted, so a median taken early describes the
JIT, not the code (the 100-candidate reconciliation case once read several
times its settled figure). SingleInvocationJob sets
`DOTNET_TC_CallCountingDelayMs=0` and the classes warm up for 30 to 60
iterations. Do not switch tiering off to get a flat series: it is flat at a
multiple of the settled figure, because nothing is PGO-optimized. Read the
per-iteration series in the JSON export before trusting a median; one that
falls between its first and last quarter was measured while the JIT was still
working. These runs are also the ones that suffer when something else is using
the machine — check the load first.

Authentication runs against a SQLite file in WAL mode rather than `:memory:`,
because its cost is the round trips.

Where a benchmark has to mirror a private piece of production code because no
seam exists (the relay's buffering loop, the payer page's token lookup), it
says so in its summary; the copy is kept in step by hand.

Results live in README.md under Performance -> Benchmarks, and are expected to
be re-run and updated when the path they measure changes. Do not restate them
anywhere else; two copies of a number drift.
