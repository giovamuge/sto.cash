# Reconciliation

Reconciliation has two mechanisms of equal standing. The payment token is the
fast path, available when the bank echoes the reference back; multi-signal
agreement is the normal path when it does not, which in Italy is the prevailing
case rather than the exception. Neither is a degraded form of the other, and the
default weights say so: Iban 3, Amount 2.5, Reference 2, Counterparty 1.5,
Date 1, Currency 0.5 — the reference is not even the highest-weighted signal.

A parsed notification may contain: provider; token; amount; currency; IBAN (of
the payer, when the notification carries one — e.g. from a PDF contabile);
received timestamp.

A valid token must match an existing pending payment.

In Cloud mode it must also belong to the account the message was delivered
to. The token proves _which_ payment is meant, not that a payment happened,
and it is not secret: it goes in the transfer reference and is rendered on
/pay/{token}, so the payer holds it. A mismatch returns TokenOwnerMismatch
rather than TokenNotFound — the distinction separates a typo from someone
forging a notification for a payment they owe. SelfHosted skips the check:
the operator owns the ingestion mailbox, so everything in it is theirs.

When amount and currency are available, validate them as well.

## Expiry: the bank's time decides

Whether money came in time is judged by when the bank sent the notification
(notification.ReceivedAt), never by when StoCash processed it — the owner's
decision, 2026-11-03. A worker outage or a relay retry must not turn money
that arrived before the deadline into an expired request, so Payment.IsOpenAt
is the one rule: a request already marked Expired is still settled, or
flagged, by a notification sent before it expired, and the candidate search
includes such requests. A notification sent after the deadline marks a
request still waiting as Expired and settles nothing.

Concurrent writers (the worker, a relay retry, the owner) are serialized by
the payment's row version: the loser reloads and is judged again against what
the winner left, so a payment is settled — and announced — once.

## The integrator's callback

Reconciliation never calls an integrator. A transition queues an event on the
payment itself (`CallbackEvent`, `CallbackSequence`, `CallbackAttemptsLeft`):
`payment.paid` when it is settled, by a notification or by hand,
`payment.needs_review` when it is flagged, `payment.expired` when it expires —
in the bulk sweep too, which queues it in the same statement. One event is owed
at a time, the latest; a replayed notification reports AlreadyPaid and queues
nothing. The call is made by `PaymentCallbackDelivery`, after the batch in a worker run and
right after the one message on the relay, with a short timeout, and retried by
the following worker runs until the attempts run out. Each attempt is claimed
by saving against the row version first, so two processes cannot both make it.

## Fallback reconciliation (no token)

Some notifications never echo the causale/token anywhere. When no token was
found, PaymentCandidateResolver loads every pending payment of the attributed
owner that either matches the notification's IBAN or matches its amount and
currency exactly, and was created within PaymentOptions.FallbackMatchWindow
and had not expired when the bank sent the notification.

Those candidates are ranked together by CandidateScorer rather than resolved by
ordered tiers. The score is the weighted share of the _notification's own_
signals the payment agrees with — IBAN, amount, currency, counterparty name,
transaction date, and a degraded token found in the causale. The denominator is
fixed by the notification, not by the candidate, so every candidate is judged
against the same evidence and the scores are directly comparable; a signal the
notification does not carry is absent from both sides rather than counted
against anyone. Weights live in ReconciliationOptions.Weights.

Money cannot pay a request made after it arrived: a candidate must have been
created before the notification's ReceivedAt, give or take a day, because a
bank credit carries a date and not a time. A NeedsReview payment is a candidate
only for a bank credit, which is stronger evidence than the email that left it
there.

One candidate settles the notification directly. Several: the winner must clear
both MinimumScore and MinimumMargin over the runner-up, otherwise every
candidate is flagged NeedsReview rather than guessed. Zero candidates: the
notification is logged and dropped (no payment exists to attach anything to).

Ranking rather than tiering is what lets an exact amount pick the right payment
out of several sharing an IBAN — a case the old ordered tiers sent to manual
review.

The counterparty signal compares Payment.PayerName to the name a notification
carries. It may only break a tie between candidates that already agree on
amount or IBAN; it can never find, identify or settle a payment on its own, and
nothing depends on the owner having filled it in.

## The same transfer, told twice

A transfer announced by email is later read again in the bank's ledger. Before
the fallback, a tokenless bank credit is therefore compared with the payments
settled in the 7 days before it by anything but the bank
(ReconciliationService.SameTransfer). A waiting request wins only by beating
the likeliest settled one by MinimumMargin. Otherwise the credit confirms the
payment email settled, whose evidence becomes Bank; if the owner had settled it
by hand and requests are waiting, those go to NeedsReview.

Known limit: the reverse order. An email without a token that arrives after
the bank settled its transfer can still settle another request of that amount.

## The interpretation gate

TransactionGate runs across all of the above and decides how far a notification
may go, from the interpretation alone: Confirm, Review (match it, but flag it
NeedsReview for a person), or Ignore (not a payment event; touch nothing).

- A confident NotATransaction or BalanceUpdate is ignored.
- A confident Debit, Fee, Rejected or Refund may match but never settles.
- An overall confidence below MinimumInterpretationConfidence flags for review.

"Confident" means the kind confidence reached KindBlockConfidence; under it the
kind is treated as no opinion, so a misclassification costs at most a manual
confirmation. TransactionKind.Unknown — what a purely deterministic parse
produces — never blocks anything.

The token path keeps its exact, unconditional _lookup_, and a message carrying
a token is never Ignored: the strictest verdict available to it is Review. But
it is no longer unconditional in what it may do — a notification saying the
transfer was rejected must not settle the payment it names, however exact the
token.

## Future reconciliation modes (roadmap, not implemented)

Recorded for later: recurring payments, and subscriptions shared across
multiple people (a recurring payment with several payers, needing to identify
which person paid a given cycle).

Recommendation for when this is designed: give each participant their own
unique per-cycle payment token, reusing the existing token-based
reconciliation as-is, rather than matching by an identity signal (email,
IBAN, PayPal name). This stays consistent with the privacy-first/no-PII-in-
token principle, and is more robust than parsing identity data out of
notifications that don't reliably contain it. IBAN is reliably present in
bank PDF contabili and could be a secondary/fallback signal later, but
token-per-participant should remain the primary mechanism.
