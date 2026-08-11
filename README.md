# sto.cash

StoCash is a privacy-first payment notification and reconciliation service.

The current project is an experimental MVP.

## Stack

- .NET 10
- ASP.NET Core
- EF Core 10
- SQLite
- Docker

## Development

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/StoCash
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