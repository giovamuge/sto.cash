# sto.cash — product

The source of truth for what sto.cash is, who it is for, how it is sold and
in what order it is built. `docs/REDESIGN.md` and `docs/TASKS.md` stay the
source of truth for the Cloud-mode safety work; this document is the layer
above them. Decided with the owner on 2026-12-17.

---

## 1. What it is

Getting paid by bank transfer, without a payment processor. sto.cash creates a
payment request, gives the payer what they need to pay it (IBAN, reference,
EPC QR), notices when the money arrives and tells whoever asked.

It never moves money. It does not initiate payments, hold funds or charge
cards. Every claim it makes about a payment is backed by evidence, and the
kind of evidence is always stated.

## 2. Modules

Five modules, all of which already exist in some form. New work is placed in
one of them; a feature that fits none needs a reason.

| Module        | Owns                                                                                 | Where today                                                   |
| ------------- | ------------------------------------------------------------------------------------ | ------------------------------------------------------------- |
| **Request**   | Creating payments: API, payment codes (§5), collections, schedules, public profile   | `Application/Payments`, `Schedules`, `Profiles`               |
| **Collect**   | What the payer sees: `/pay/{token}`, IBAN and reference, EPC QR, wallet pass         | `PublicPaymentEndpoints`, `web/`, `Mobile`                    |
| **Detect**    | Evidence that money arrived: forwarded email, IMAP, Gmail direct, bank feed (§4)     | `StoCash.Email`, `Identity` (Gmail), `StoCash.Banking` (new)  |
| **Reconcile** | Deciding which payment a piece of evidence settles, or leaving it for review         | `Application/Reconciliation`                                  |
| **Notify**    | Telling the integrator: signed webhooks, retries, events                             | `Application/Webhooks`, callback delivery                     |

## 3. Editions and licence

**Licence: FSL-1.1-ALv2** (`LICENSE.md`). Anyone may use, modify and
self-host sto.cash for any purpose, commercial internal use included, except a
Competing Use: offering it to others as a commercial product or service that
substitutes for it. Each version becomes Apache 2.0 two years after release.
It is source-available, not OSI open source; say "source-available" in public
copy.

One licence for the whole repository. There is no `ee/` directory and no
licence-key gating: what the Cloud edition adds is operated, not withheld.

| | **Self-hosted** | **Cloud** |
| --- | --- | --- |
| Request, Collect, Reconcile, Notify | all | all |
| Detect: email | the operator's own mailbox over IMAP | managed ingest domain, forwarding with OTP self-test |
| Detect: Gmail direct | only with the operator's own Google client | sto.cash's verified Google app |
| Detect: bank feed | the operator's own Enable Banking application | sto.cash's Enable Banking production contract |
| Billing, plans, quotas | none | yes |

`Deployment:Mode` (`Cloud` / `SelfHosted`) remains the only switch in the
code. Billing, when it comes, is the one Cloud-only piece of code, and it
gets its own assembly only once it exists.

**Contributions.** External pull requests are accepted only under a
contributor licence agreement, so the owner can keep licensing the Cloud
edition. Until one is in place, external contributions are not merged.

## 4. Evidence: email and bank feed

Every settlement records **what proved it**:

| Evidence  | Source                                       | Strength                      | Latency               |
| --------- | -------------------------------------------- | ----------------------------- | --------------------- |
| `Email`   | bank notification, forwarded or read in place | indirect: the bank sent mail | seconds               |
| `Bank`    | account transactions over PSD2 (Enable Banking) | direct: the bank's ledger    | up to 4 reads a day   |
| `Manual`  | the owner's confirm-paid / mark-paid          | the owner's word             | —                     |

- Evidence is a field on the payment, not a new state. The public states stay
  Pending, Paid, Failed, Expired, NeedsReview.
- A bank transaction becomes the same kind of signal an email does (amount,
  currency, IBAN, counterparty, date, reference) and goes through the same
  `ReconciliationService`. No second matching engine.
- Email is the fast signal (with SEPA Instant, a transfer lands in seconds);
  the bank feed is the authoritative one. A bank transaction may settle a
  payment that email left in NeedsReview, and confirms one email already
  settled, rather than paying a second request of the same amount. Money never
  pays a request created after it arrived. The feed never reverses a Paid payment on its own: a mismatch is flagged
  for the owner.
- The rules in `CLAUDE.md` still hold: a debit, fee, refund or rejection never
  settles anything, and reconciliation is idempotent per transaction id.

**Enable Banking adapter (`StoCash.Banking`)**, a sibling of `StoCash.Email`
behind a port in `Application/Abstractions`:

- Account information only (AIS), read-only. No payment initiation.
- The owner connects an account through the bank's own consent screen; the
  session is stored encrypted like the Gmail grant (SecretProtector) and is
  re-requested when consent expires (at most 180 days).
- The sync is a Worker job started by the systemd timer, one run, no in-process
  loop, within PSD2's four unattended reads per account per day.
- Only incoming credits are kept, only long enough to match; the rest of the
  account's history is not stored.
- `~/Repo/fine` (Rust) already implements the Enable Banking client — signed
  JWT, sessions, consent — and is the reference for porting it.
- Self-hosted: each operator registers their own Enable Banking application
  (restricted mode covers accounts the operator owns). Cloud: needs a
  production contract with Enable Banking; confirm terms and pricing with them
  before the bank feed is promised in any Cloud plan.

As built: `Payment.Evidence` (Email, Bank, Manual) on every settlement;
`POST /bank-connections/authorize` and the console's `/banks/callback`;
`stocash-worker bank-sync` on its own hourly timer, each account read at most
every 6 hours with a 5-day overlap, a credit offered once (a digest is kept
while its day is in the window). Connecting lives on the account's page, in
the console and the app ("Movimenti del conto").

## 5. Asking for a payment: three levels

One resource — the payment, with its token — and three ways to create it,
from no code to full integration. Choose the lowest level that does the job.

### Level 1 — Payment code (no code at all)

The owner defines a **payment code** in the console, one per kind of order:

| Field        | Example                                                     |
| ------------ | ----------------------------------------------------------- |
| Code         | `CORSO25`, unique per profile, readable                     |
| Title        | "Ceramics course fee"                                       |
| Amount       | 25.00 EUR, fixed (or explicitly open, for donations only)   |
| Payout account | which account receives it                                 |
| Max quantity | optional                                                    |
| Validity     | until a date, and/or a maximum number of payments          |

The link builds on the public profile:

```
sto.cash/{slug}/{code}
sto.cash/giulia/CORSO25?ref=ORD123&name=Mario%20Rossi&email=mario@example.com&qty=2
```

The URL carries **labels only**, all optional: `ref` (the integrator's own
id), `name`, `email` (prefill fields the payer can correct), `qty` (bounded by
the code). Nothing in the URL decides an amount or an account. A return URL
and an open amount for donations are left for later (the hosted checkout,
level 3, is where a return URL belongs).

Flow: the payer opens the link and sees title, amount and prefilled fields →
presses "Get payment details" → only then is a payment created, with its own
token → they land on `/pay/{token}`. From there everything is unchanged.
The same code and `ref` return the same payment: reloading never duplicates.

Security model:

- **The code is not a secret.** It is a price list entry; anyone with the link
  may ask to pay. That is the point.
- **Amount and account live on the server**, so editing the URL changes
  nothing that matters. This is the hole PayPal's unhosted buttons had and its
  hosted buttons closed.
- **`ref`, `name`, `email` are the payer's claims, not identities.** Someone
  can reuse another order's `ref`, but the amount is the code's, so at worst
  they pay for someone else's order. That is why codes used for orders must
  have a fixed amount; an open amount is for donations.
- **Integrators check the webhook**: on `payment.paid`, confirm that code and
  amount match the order before fulfilling it (the PayPal IPN rule).
- **Abuse** is bounded by: creation on confirm only, a cap of 200 unpaid
  payments per code, expiry, validation before the code counts a payment (a
  malformed link cannot use up a limited code), field length limits, text-only rendering everywhere
  (payer page and owner console), the existing per-visitor rate limit, and
  later Cloudflare Turnstile/WAF in front.
- **The page never sends email** to an address taken from the URL: that would
  make it a spam relay. The payer keeps the `/pay` page.
- A profile with a passcode does not ask for it on a code link: sharing the
  link is the owner's decision.

Domain name: `PaymentCode` ("codice" in the UI). Not "PaymentLink":
`PaymentLinkEvent` already names payer-page events.

### Level 2 — API

`POST /payments` with an API key. Returns the token, the reference, the payer
page URL. Used by anything with a backend, and by automation tools. What makes
it reliable for integrators (docs/api.md: Idempotency, Callbacks, Test mode):

- `Idempotency-Key` on create: a retry returns the first payment, a reused
  key with another body is a 409;
- `reference` and `metadata`, the integrator's own labels, in every response
  and webhook;
- typed events `payment.paid`, `payment.needs_review`, `payment.expired`, a
  signed POST with a stable event id, retried by each worker run;
- test-mode keys (`sk_test_`): test payments no notification settles, and
  `POST /payments/{id}/simulate` to choose their outcome, in any environment.

A signed link (`?amount=…&exp=…&sig=HMAC`) is deliberately **not** built now:
variable amounts belong to the API. It can be added later as an optional
parameter without breaking payment codes.

### Level 3 — Hosted checkout

`POST /checkout-sessions` (amount, currency, `external_reference`, metadata,
`success_url`, `cancel_url`, expiry) → redirect the payer to a sto.cash page
that shows the transfer details and live status, and returns them to
`success_url` once Paid. It is honest: it does not pretend to take a card
payment, it accompanies a transfer. Built on the same payment and payer page.

As built: no separate session object. A checkout is a payment created with
`successUrl` and `cancelUrl`; its payer page leads back to them and returns
the payer on its own once Paid (docs/api.md, "Hosted checkout"). The WooCommerce
and pretix integrations send the buyer through it.

### Where each tool fits

| Tool                    | No code                                                                      | With automation                                                     |
| ----------------------- | ---------------------------------------------------------------------------- | ------------------------------------------------------------------- |
| Google Forms            | confirmation message links `sto.cash/{slug}/{code}`; payer types their name | Apps Script on submit calls the API, emails the link with `ref`     |
| Tally, Typeform, Jotform| end-of-form redirect with `?ref={id}&name=…&email=…`                         | —                                                                   |
| Eventbrite              | static code link in the order confirmation                                   | n8n/Make on `order.placed`, `ref` = order id; marking paid back is manual |
| WooCommerce             | —                                                                            | plugin: offline gateway, order completed on webhook                 |
| pretix                  | —                                                                            | payment provider plugin (the ticketing target, ahead of Eventbrite) |
| Shopify                 | —                                                                            | manual payment method + app marking the order paid on webhook       |
| Own site / printed QR   | the code link or its QR                                                      | API                                                                 |

Eventbrite is the weakest fit: it does not accept third-party processors in
general, and no documented API to mark an offline order paid was found. Do
not lead with it.

## 6. Order of work

1. Close what remains of `docs/TASKS.md` (Cloud-mode safety).
2. Payment codes (§5, level 1), web and mobile together.
3. API hardening (§5, level 2): idempotency, external reference, metadata,
   events, test mode.
4. Evidence field and the Enable Banking adapter (§4), self-hosted first.
5. Integrations: n8n node and Apps Script snippet, then WooCommerce, then
   pretix. As built: `integrations/` (README there), each through
   the public API and the signed events.
6. Hosted checkout (§5, level 3).
7. Cloud: billing and plans. As built (decided 2026-12-17): no card and no
   billing provider, so the scope rule stands — Pro is paid by a yearly bank
   transfer and the operator records it by hand (`stocash-worker plan
   <email> <yyyy-mm-dd|free>`), the operator's own payment code
   (`Plans:UpgradeUrl`) taking the transfer. Free: 1 mailbox, 20 live
   requests a month, no bank feed. Pro: 3 mailboxes, no request limit, bank
   feed. Limits live in code (`PlanLimits`), apply in Cloud only, and never
   take away what an account already has. `GET /me/plan` reports plan and
   usage; a refusal is 403 `plan_limit`. No separate assembly: it is a table
   (`Subscriptions`) and one service, not billing.
8. Last: make the repository public. The checks belong to that step, not
   before: scan the full git history for secrets (it was private and
   unlicensed until then), keep `.env` files, databases and bundles out of
   it, and have a contributor licence agreement in place.
