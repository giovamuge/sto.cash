# sto.cash

StoCash is a privacy-first payment notification and reconciliation service.

The current project is an experimental MVP.

## Stack

- .NET 10
- ASP.NET Core
- EF Core 10
- SQLite
- Docker

## Project layout

A modular monolith: one deployable process, one assembly per layer, with
dependencies flowing in a single direction.

```
src/
  StoCash                 entry point — Program.cs, Properties, appsettings
  StoCash.Worker          one-shot ingestion job (systemd timer → docker run --rm)
  StoCash.Api             minimal API endpoints + request/response contracts
  StoCash.Email           IMAP / SMTP / parsing / mailbox-filter adapters
  StoCash.Application     use cases, ports (Abstractions/), messaging contracts
  StoCash.Infrastructure  EF Core, DbContext, entity configs, migrations
  StoCash.Domain          entities and invariants — no dependencies at all

tests/                    mirrors src/ one-to-one
  StoCash.Tests           host smoke tests (WebApplicationFactory)
  StoCash.Worker.Tests    exit-code contract
  StoCash.Api.Tests       contract mapping
  StoCash.Email.Tests
  StoCash.Application.Tests
  StoCash.Infrastructure.Tests
  StoCash.Domain.Tests
  StoCash.TestSupport     shared fakes and helpers (not a test project)

deploy/                   systemd units, install script, operations guide
```

`StoCash → StoCash.Api → StoCash.Email → StoCash.Application →
StoCash.Infrastructure → StoCash.Domain`. Nothing may reference back up the
chain. Ports live in `StoCash.Application/Abstractions/`; their adapters live
in `StoCash.Email`, so interfaces and implementations never share a folder.
`StoCash.Worker` is a second entry point over the same `StoCash.Email` layer.

## Deployment model

Two things run on the VPS, shaped differently on purpose:

| Component | Lifetime | Started by |
|---|---|---|
| `stocash` (API) | resident | `docker compose up -d` |
| `stocash-worker` | one run, then exits | systemd timer → `docker run --rm` |

Email ingestion is a **job, not a service**: no `BackgroundService`, no timer
and no delay loop inside .NET. `EmailIngestionRunner.RunOnceAsync` does one
pass and returns; the worker process exits with a meaningful code and the
container is removed. Between runs nothing .NET is resident.

Scheduling is systemd's job, so the interval changes without rebuilding — and
switching from polling to an event-driven trigger (Gmail → Pub/Sub → HTTP)
means changing the caller, not the processing code.

See **[deploy/README.md](deploy/README.md)** for build, install, verification,
exit codes, concurrency and failure behaviour.

## Development

```bash
dotnet restore
dotnet build StoCash.slnx
dotnet run --project src/StoCash
```

Run the tests (per project, or all of them):

```bash
dotnet test tests/StoCash.Domain.Tests
for p in tests/*.Tests; do dotnet test "$p"; done
```

### Code style

Enforced by `.editorconfig` + `EnforceCodeStyleInBuild`, so violations fail
the build rather than review:

- tabs for indentation, width 4;
- maximum line width 100;
- braces on **every** control-flow statement, no exceptions (IDE0011, error);
- no file longer than 150 lines (EF-generated migrations excepted).

Formatting is applied by CSharpier, which reads the same `.editorconfig`:

```bash
dotnet tool restore
dotnet csharpier format .   # rewrite
dotnet csharpier check .    # verify only, for CI
```

### Migrations

```bash
dotnet ef migrations add <Name> \
  --project src/StoCash.Infrastructure --startup-project src/StoCash

dotnet ef migrations has-pending-model-changes \
  --project src/StoCash.Infrastructure --startup-project src/StoCash
```

## Email ingestion / sending

StoCash operates its own mailbox (not the end user's) to receive forwarded
payment notifications via IMAP and to send email via SMTP. Both are generic
adapters (host/port/credentials), so any IMAP/SMTP provider works, not just
Gmail. Defaults in `appsettings.json` are pre-filled for Gmail; both are
disabled (`Enabled: false`) until configured.

For Gmail, create an [app password](https://myaccount.google.com/apppasswords)
on a dedicated Google account (2-Step Verification must be enabled) — do not
use the account's normal password.

Set credentials via `dotnet user-secrets` in development:

```bash
dotnet user-secrets set "Email:Imap:Enabled" "true" --project src/StoCash
dotnet user-secrets set "Email:Imap:Username" "you@gmail.com" --project src/StoCash
dotnet user-secrets set "Email:Imap:Password" "<app-password>" --project src/StoCash

dotnet user-secrets set "Email:Smtp:Enabled" "true" --project src/StoCash
dotnet user-secrets set "Email:Smtp:Username" "you@gmail.com" --project src/StoCash
dotnet user-secrets set "Email:Smtp:Password" "<app-password>" --project src/StoCash
dotnet user-secrets set "Email:Smtp:FromAddress" "you@gmail.com" --project src/StoCash
```

In production/Docker, use environment variables instead (double underscore
as section separator), e.g. `Email__Imap__Password`, `Email__Smtp__Password`.
For a non-Gmail provider, also override `Email__Imap__Host` /
`Email__Imap__Port` / `Email__Smtp__Host` / `Email__Smtp__Port`.