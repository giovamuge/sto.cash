# Development

Running, testing and changing the code.

```bash
dotnet restore
dotnet build StoCash.slnx
dotnet run --project src/StoCash

for p in tests/*.Tests; do dotnet test "$p"; done
```

Swagger UI is served at `/swagger`, in Development only. The console has its own
guide: [web/README.md](../web/README.md).

## The whole flow without inbound mail

Real forwarded mail needs the Cloudflare tunnel
([deploy/cloudflare/README.md](../deploy/cloudflare/README.md), "Local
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

## Code style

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

## Dependencies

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

## Migrations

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


## Postman

[`postman/StoCash.postman_collection.json`](../postman/) is a runnable end-to-end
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

## The whole product, live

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
