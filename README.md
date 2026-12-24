<p align="center">
  <img src="docs/brand/cover.png" alt="sto.cash: get paid by bank transfer, know when it lands." width="100%">
</p>

# sto.cash

You send a payment link. Whoever owes you money pays with an ordinary bank
transfer. sto.cash notices it arrived and marks the request paid.

It reads the "you have received a transfer" email your bank already sends, or,
if you prefer, a read-only feed of the account. It never moves or holds money.

> **Experimental.** It works and is tested, but try it alongside your current
> way of checking payments before relying on it.

## How it works

1. You create a request and share its link.
2. The payer sees the IBAN, the amount, a QR code for their bank's app and a
   short reference such as `PAYX7K29Q4M`.
3. Your bank emails you about the transfer.
4. sto.cash matches it, by the reference or by amount, IBAN, name and date.
   If two requests could fit, it asks you instead of guessing.

<p align="center">
  <img src="docs/brand/console.png" alt="The console's home: accounts, one payment to review and the latest requests." width="820">
</p>

There are also fixed-price public links, recurring requests with reminders,
signed webhooks, an API, and [integrations](integrations/README.md) for
WooCommerce, pretix, n8n and Google Forms. The interface is in Italian and
English.

## Run it yourself

You need Docker and a mailbox that receives your bank's emails.

**1. Get the code**

```bash
git clone https://github.com/giovamuge/sto.cash.git
cd sto.cash
```

**2. Create `.env`** with your mailbox. For Gmail, use an
[app password](https://myaccount.google.com/apppasswords), not your own
password.

```ini
Deployment__Mode=SelfHosted
ConnectionStrings__Default=Data Source=/data/stocash.db
PUBLIC_URL=http://localhost:3000
Auth__PublicBaseUrl=http://localhost:3000

# Reads the bank's notifications
Email__Imap__Enabled=true
Email__Imap__Host=imap.gmail.com
Email__Imap__Username=you@gmail.com
Email__Imap__Password=your-app-password

# Sends the sign-up link and the reminders
Email__Smtp__Enabled=true
Email__Smtp__Host=smtp.gmail.com
Email__Smtp__Username=you@gmail.com
Email__Smtp__Password=your-app-password
Email__Smtp__FromAddress=you@gmail.com
```

**3. Say the mailbox is yours.** The compose file is set up for hosting many
customers; this `docker-compose.override.yml` makes it a personal
installation:

```yaml
services:
  api:
    environment:
      Deployment__Mode: SelfHosted
```

**4. Start it**

```bash
docker compose up -d --build
```

Open <http://localhost:3000>, sign up and confirm your email. Add your account,
then turn on detection for it.

**5. Read the mailbox**

```bash
docker build --target worker -t stocash-worker .
docker run --rm --env-file .env -v stocash-data:/data stocash-worker
```

This checks for new mail once and exits. The first run only marks where to
start: it reads what arrives after it. To repeat it every few minutes, and to
put the service online with HTTPS and backups, follow the
[deployment guide](deploy/README.md).

### Optional: read the bank account itself

Instead of relying on emails, sto.cash can read an account's incoming transfers
through [Enable Banking](https://enablebanking.com), with a read-only consent
you give at your own bank. It is off until you add an application id and its
key: follow [Bank feed](docs/configuration.md#bank-feed).

## Privacy

- Your mailbox is only read: nothing is marked, moved or deleted.
- Bank emails are not stored, only what identifies the payment.
- There is no tracking, and the data stays in one SQLite file on your machine.

More in [how it works](docs/how-it-works.md#privacy-model).

## Documentation

| | |
|---|---|
| [How it works](docs/how-it-works.md) | Matching, privacy, architecture, known limits |
| [Configuration](docs/configuration.md) | Every setting, sign-in providers, bank feed |
| [API](docs/api.md) | Keys, routes, webhooks, hosted checkout |
| [Deployment](deploy/README.md) | A server, the scheduled jobs, backups |
| [Development](docs/development.md) | Running from source, tests, conventions |
| [Performance](docs/performance.md) | Cost and benchmarks |
| [Before v0.1.0](docs/first-release.md) | What is left to try with real accounts |
| [Product](docs/PRODUCT.md) | Where it is going, and why |

Want to help? See [CONTRIBUTING.md](CONTRIBUTING.md). Found a vulnerability?
See [SECURITY.md](SECURITY.md).

## License

Source-available under the [Functional Source License](LICENSE.md): use,
change and self-host it freely, also at work, but do not sell it as a competing
service. Each version becomes Apache 2.0 after two years.
