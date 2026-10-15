# Benchmarks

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
