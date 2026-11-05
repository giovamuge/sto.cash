# Tests

Important domain behavior must have automated tests. At minimum:

- payment creation;
- token generation, uniqueness and matching;
- amount and currency matching;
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
- hostile input: a digit run longer than the thread stack, and a number too
  large for a decimal, both parse to "no amount" and leave the rest of the
  message readable; markup that never closes and a body of megabytes are
  parsed within a fixed time (every pass over a message is linear).

The phrasing tests must also pin what DeterministicEmailParser alone extracts
from those same messages (nothing), so the delta the semantic pass is
responsible for stays visible rather than becoming folklore.

Prefer unit tests for domain logic and integration tests for EF Core behavior.

## Layout

tests/ mirrors src/ one-to-one. A test project references exactly the one
assembly it covers, so a test cannot accidentally depend on a layer its
subject does not.

tests/StoCash.TestSupport holds shared fakes and helpers (SqliteTestDatabase,
FakeTimeProvider, FakeEmailSender, MinimalPdfBuilder). It is a plain library,
not a test project. tests/Directory.Build.props adds the test SDK only to
projects whose name ends in `.Tests`.

tests/StoCash.Tests boots the real host with WebApplicationFactory and is
the only place composition itself is exercised: an unbound port, a handler
that cannot be bound from DI, or a broken migration chain fails there and
nowhere else. Keep at least one such smoke test.

Each project declares the namespaces it needs as global `<Using>` items in
its csproj, so test files start at the first test.
