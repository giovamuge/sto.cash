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

## Local development

The same Worker can feed the API running on your machine, through a
Cloudflare tunnel that exposes only `/inbound/email`. Once:

```bash
brew install cloudflared
cloudflared tunnel login
cloudflared tunnel create stocash-dev            # writes ~/.cloudflared/<id>.json
cloudflared tunnel route dns stocash-dev ingest-dev.example.com
cp deploy/cloudflare/tunnel.yml.example ~/.cloudflared/stocash-dev.yml   # fill in the id
```

Point the Worker at that host (`INGEST_URL = "https://ingest-dev.example.com/inbound/email"`
in `wrangler.toml`, then the VS Code task "cloudflare: deploy email worker"),
and give the local API the same settings as production would have, in `.env`:
`Ingest__Domain` (the domain Email Routing's catch-all covers) and
`Ingest__RelaySecret` (the Worker's `INGEST_SECRET`).

Then each time: the launch configuration **API + email tunnel** (or the
compound **Full stack + email tunnel**) starts the tunnel before the API and
stops both when debugging stops. From a terminal: `scripts/tunnel.sh start`,
`status` (connected, and the API answering through it), `logs`, `stop`.

To test the flow without the tunnel, see "The whole flow without inbound
mail" in docs/development.md.

## Limits

Email Routing is free. It allows 200 rules per domain — irrelevant here, since
one catch-all covers every customer — and inbound messages up to 25 MiB, the
same limit the API enforces.
