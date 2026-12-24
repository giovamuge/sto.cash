# Integrations

Ready-made ways to ask sto.cash for a payment from the tools people already
use. Each one goes through the public API (`POST /payments` with an API key,
`payments:write` scope) and, where it must act on the result, the signed events
(docs/api.md, "Callbacks"). None of them is part of the service: they live here
so they change in step with the API.

|                                     | What it does                                                                                                             | Proof                                                                                                            |
| ----------------------------------- | ------------------------------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------- |
| [apps-script](apps-script/Code.gs)  | Google Forms: each response becomes a payment, and sto.cash emails the payer the link                                    | `node --test integrations/apps-script`                                                                           |
| [n8n](n8n/)                         | `sto.cash` node (create, get) and `sto.cash Trigger` (paid, needs review, expired), e.g. for Eventbrite's `order.placed` | `npm test` in `integrations/n8n`                                                                                 |
| [woocommerce](woocommerce/stocash/) | Payment gateway: the order waits on hold, and completes when the transfer is seen                                        | `integrations/live.sh woocommerce`                                                                               |
| [pretix](pretix/)                   | Payment provider: the order payment stays pending, and is confirmed when the transfer is seen                            | signature: `python3 -m unittest discover -s integrations/pretix/tests`; in pretix: `integrations/live.sh pretix` |

Rules every integration keeps:

- **Keyed creation.** The `Idempotency-Key` is the tool's own id for the order
  (form response, order, order payment), so a retried trigger or checkout asks
  once.
- **Signed events only.** A receiver needs the account's `whsec_` key
  (`POST /webhooks/secret/rotate`) and refuses a call whose `StoCash-Signature`
  does not verify, or is older than five minutes. Each event id is handled
  once.
- **Check before fulfilling.** `payment.paid` completes an order only when the
  amount and currency are the order's; anything else becomes a note for a
  person. `payment.needs_review` is never treated as paid.
- **Test first.** A `sk_test_` key creates test payments that no bank
  notification settles; `POST /payments/{id}/simulate` sends their events.

## Google Forms (Apps Script)

On the form: Extensions → Apps Script, paste `apps-script/Code.gs`, set the
Script properties listed at its top (`STOCASH_API_URL`, `STOCASH_API_KEY`,
`STOCASH_AMOUNT`, …), run `install` once. Turn on "Collect email addresses",
or name the email question in `STOCASH_EMAIL_QUESTION`. Without automation, a
payment code link in the confirmation message does the same with no key at
all (docs/PRODUCT.md §5).

## n8n

`cd integrations/n8n && npm install && npm run build`, then install the folder
as a community node (Settings → Community nodes, or `npm install` it in
`~/.n8n/custom`). Create a payment with the `sto.cash` node, giving the
`sto.cash Trigger`'s production URL as Callback URL; put the signing key in the
credentials so the trigger verifies every call.

## WooCommerce

Copy `woocommerce/stocash` to `wp-content/plugins/`, activate it, and fill in
WooCommerce → Settings → Payments → sto.cash. Works in the classic and the
block checkout, and with HPOS. Events arrive at
`/wp-json/stocash/v1/events`, which the plugin gives sto.cash on every payment.

## pretix

`pip install -e integrations/pretix` in pretix's environment, run
`python -m pretix migrate` and `rebuild`, then enable the plugin on the event
and fill in Settings → Payment → sto.cash. Events arrive at
`/{organizer}/{event}/_stocash/webhook/`.
