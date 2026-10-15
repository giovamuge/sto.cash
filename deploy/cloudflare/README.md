# Inbound mail through Cloudflare Email Routing

Every connected mailbox already has its own address on the ingest domain
(`v1…@in.sto.cash`), derived from the mailbox id when the user chooses
forwarding. Nothing is created per customer — not in StoCash, not in
Cloudflare. One catch-all rule covers every address, present and future.

```
bank → customer's Gmail → filter forwards → v1…@in.sto.cash
     → Cloudflare MX (catch-all) → Email Worker → POST /inbound/email → StoCash
```

## Why a Worker, not a plain forward

A plain Email Routing forward to StoCash's own inbox loses the envelope: the
inbox writes its own `Delivered-To` on top, and the alias survives only as an
`X-Original-To` header that anyone able to mail that inbox directly could also
write — enough to have a message credited to someone else's account. The
Worker reads `message.to`, the address Cloudflare's MX accepted the message
for, and signs it together with the raw bytes. StoCash attributes from that
signed recipient and never from the message's own headers.

It is also lighter: messages arrive as they are delivered instead of on the
next IMAP poll, and mail for an address nobody holds costs StoCash one indexed
lookup and no parsing.

## Setup

1. **Domain.** Add the ingest domain (or its parent zone) to Cloudflare and
   enable **Email → Email Routing**. Cloudflare writes the MX and SPF records.
2. **Secret.** Generate one: `openssl rand -hex 32`. Put it in the API's
   environment as `Ingest__RelaySecret` and restart the API.
3. **Worker.** In this folder:

   ```bash
   cp wrangler.toml.example wrangler.toml   # set INGEST_URL (and FALLBACK_TO)
   npx wrangler deploy
   npx wrangler secret put INGEST_SECRET    # the same value as step 2
   ```

4. **Fallback (recommended).** Add a destination address under Email Routing →
   Destination addresses and verify it, then set it as `FALLBACK_TO`. Whenever
   StoCash cannot take a message (API down, wrong secret) the Worker forwards a
   copy there instead of losing it.
5. **Route.** Email Routing → Routing rules → **Catch-all** → action *Send to a
   Worker* → `stocash-inbound`. Enable it.

## Verify

Connect a mailbox in the app, copy its ingest address, and send it any email.
The API log shows the message attributed (or, for a made-up address, discarded
as not a live ingest address). Gmail's forwarding confirmation code for that
address reaches the app through the same path, so the whole Gmail setup works
unchanged.

## Limits

Email Routing is free. It allows 200 rules per domain — irrelevant here, since
one catch-all covers every customer — and inbound messages up to 25 MiB, the
same limit the API enforces.
