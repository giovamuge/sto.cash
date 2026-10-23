# StoCash — redesign notes

Review of `sto-2.cash-main` at the state of the uploaded snapshot, written to be
actioned against the repository. Every claim about current behaviour cites the
file it came from, so it can be checked rather than trusted.

Reading order matters. Section 1 is a set of defects that make the `Cloud`
deployment mode unsafe to expose; nothing else should ship before them. Sections
2–7 are product work that depends on those foundations. Section 8 is
documentation that currently contradicts the code.

---

## 0. What is already right, and should not be touched

Stated first because a redesign document that only lists problems invites
rewriting things that work.

- **No Gmail/Outlook OAuth, in either direction.** Generating importable Gmail
  filter XML and Sieve scripts instead of holding mailbox credentials is the
  single best structural decision in the project. `gmail.readonly` is a
  _restricted_ scope requiring an annual third-party security assessment
  (roughly $500–4,500/yr, revalidated every 12 months, 2–8 weeks of review
  during which only 100 test users are allowed). Programmatic filter creation
  needs `gmail.settings.basic`; programmatic forwarding setup needs
  `gmail.settings.sharing`, also restricted. The feature that looks most
  convenient is the most expensive one, permanently. **Do not reintroduce
  OAuth-based mailbox access.**
- The modular monolith with one assembly per layer and dependencies enforced by
  project references.
- The n-gram prototype classifier instead of an LLM or a sentence encoder, and
  the reasoning recorded for it in the README.
- Scheduling delegated to systemd rather than a `BackgroundService`.
- Opaque credentials stored as SHA-256 digests, no JWTs.
- EPC069-12 built server-side at version 002 with the standard's constraints
  enforced rather than assumed.

---

## 1. Blocking defects in `Cloud` mode

These are one problem seen from four angles. In `SelfHosted` mode none of them
exist, because owning the mailbox _is_ the proof of both attribution and
authenticity. `Cloud` mode moves the delivery point to a shared mailbox that
accepts mail from the whole internet, and the code still behaves as though the
old guarantees hold.

### 1.1 One global ingest address, disclosed to every customer

`StoCash.Api/Endpoints/NotificationSourceEndpoints.cs` → `GetFilterAsync` passes
`imapOptions.Value.Username` as `MailFilterRequest.ForwardToAddress`. Every
customer's generated filter therefore contains the same destination. It stops
being a secret after the first user, and there is nothing in an incoming message
that says which tenant it belongs to.

### 1.2 Cross-tenant attribution

`StoCash.Application/NotificationSources/NotificationSourceResolver.Match`
iterates _all_ `NotificationSource` rows across _all_ owners and returns the
first whose `SenderPattern` is contained in the message's `From`.

Two customers of the same bank share a sender pattern. Whoever registered
`@intesasanpaolo.com` first receives the attribution for every forwarded Intesa
notification, regardless of who forwarded it. This is not an edge case; it is
what happens to the second user of any bank.

`NotificationSource.MatchesSender` additionally uses an unanchored
`string.Contains`, so `@intesasanpaolo.com` also matches
`noreply@intesasanpaolo.com.attacker.tld`.

### 1.3 The token path skips ownership, and the token is a bearer credential

`StoCash.Application/Reconciliation/ReconciliationService.ReconcileAsync`
documents that the token path ignores `ownerUserId` because a token is globally
unique and is itself the proof of which payment is meant.

The token proves _which_ payment. It does not prove _that a payment happened_.
And it is not secret: it goes in the transfer reference, it is rendered on
`/pay/{token}`, and it is handed to the payer by design.

Combined with 1.1, the full attack is three steps:

1. The payer receives `PAYX7K29Q4M` and knows the ingest address (it is in every
   customer's filter).
2. They send a message to it with `From: noreply@intesasanpaolo.com` and a body
   reading like an incoming-transfer notification for the right amount.
3. `DeterministicEmailParser` extracts the token, the token path does not ask
   whose message it is, `Payment.TryMarkPaid` runs, and the callback fires.

No SPF/DKIM/DMARC verification exists to stop this — the README lists it under
"Not implemented".

### 1.4 The webhook secret is a value the payer holds

`StoCash.Application/Webhooks/PaymentCallbackNotifier` signs the callback with
`payment.Token`. The comment justifies this by saying the receiver already holds
it, having created the payment. So does the payer. The signature therefore does
not distinguish StoCash from the person who owes the money, and a forged
"paid" callback can be sent directly to the integrator.

### Fixes

1. **Per-mailbox ingest address** (design in §2.1–2.2). Attribution moves from
   message content to the channel the message arrived on.
2. **`From` demoted from identifier to check.** Anchor it at a domain boundary
   rather than `Contains`.
3. **Ownership enforced on every path.** The owner resolved from the ingest
   address must equal `payment.OwnerUserId`, token match or not.
4. **DKIM/ARC verification and evidence levels** (§2.6).
5. **Per-account webhook secret**, independent of any payment token (§6).

Note that none of this touches the parser or the scorer. The gap is entirely in
the attribution layer, which `SelfHosted` mode never needed and `Cloud` mode
never grew.

---

## 2. Ingest addressing and email authenticity

### 2.1 The unit is the mailbox, not the source

The natural instinct is one ingest address per `NotificationSource`, so each bank
can be revoked independently. Gmail makes that the wrong default.

Every forwarding address requires a full Google verification round trip: add the
address, Google mails a code to it, the user pastes the code back. It is the
heaviest step in the whole onboarding. One address per source means three banks
cost three verifications. One address per connected mailbox means one, forever.

Nothing is lost. The address only has to answer _whose message is this_. Which
bank it is gets resolved afterwards, among that user's own sources, using the
sender and the DKIM `d=` domain. The cross-tenant defect of §1.2 was a broken
hop between _users_, not between one user's banks.

|                        | Per mailbox   | Per source   |
| ---------------------- | ------------- | ------------ |
| Google verifications   | one           | one per bank |
| Tenant attribution     | solved        | solved       |
| Revocation granularity | whole mailbox | single bank  |

Default to per mailbox. Keep per source as an option for users who want to
detach one bank, and for Sieve users, where no verification step exists and the
extra addresses are free.

This requires an entity that does not exist yet. `NotificationSource` carries a
loose `MailboxAddress` field, repeated on every source. Extract a
**`ConnectedMailbox`**: it owns the ingest address, the forwarding-verification
state, and the confirmation code intercepted from Google (§2.7). Sources then
belong to a mailbox.

### 2.2 Address format

Do **not** use plus-addressing. The `+` is stripped or normalised by too many
hops, and Gmail's forwarding-address field is not worth gambling on. Use an
opaque local part on a dedicated subdomain:

```
7f3a9c2b41e8@in.sto.cash
```

Nothing is provisioned. No mailbox is created per customer, and the mail server
is never touched when a user signs up. A catch-all sits on `in.sto.cash` and the
address becomes a pure function of the mailbox id:

```csharp
// Derive. No row written, no mailbox created.
public static string AddressFor(Guid mailboxId, byte[] serverKey)
{
    Span<byte> digest = stackalloc byte[32];
    HMACSHA256.HashData(serverKey, mailboxId.ToByteArray(), digest);
    return $"{Version}{Base32.Encode(digest[..8])}@{Domain}";
}

// Resolve inbound.
public static bool TryResolve(string localPart, byte[] serverKey, out Guid mailboxId)
```

The inbound direction cannot invert an HMAC, so pick one of two shapes:

- **indexed lookup** — store the local part in an indexed column on
  `ConnectedMailbox`, written once at creation. Shorter address, one query;
- **id in the local part** — `v1<base32(id)><base32(mac[..5])>`, with the HMAC
  acting as a signature rather than an identifier. Genuinely stateless, longer
  address.

Eight bytes of MAC is 64 bits, generous for an email address; five bytes (40
bits) is fine if length matters, because the real defence against enumeration is
the rate limit on the MX, not the entropy.

The version prefix carries rotation. Rotate `serverKey` and old addresses stop
validating but remain recognisable as ones you issued, so they are discarded as
`Unattributed` (§2.6) rather than treated as unknown, and you know whom to ask to
redo the setup.

`in.sto.cash` holds the MX and never sends. `mail.sto.cash` sends and never
receives. Independent reputations.

### 2.3 Why not a security code in the subject line

Asking the user to have their forwarding rule tag the message with a code
assigned to them is not available on Gmail, and would be weaker than the address
even if it were.

A Gmail filter cannot modify a message. The action properties the format
supports are exactly: apply label, skip inbox, mark as read, star, forward to,
delete, never send to spam, mark important / not important, categorise. There is
no action that rewrites the subject or adds a header. The user could only do it
by forwarding manually, one message at a time.

Sieve has `editheader` (RFC 5293) and could `addheader`, but the extension is
frequently disabled on managed installations, and it would leave two different
attribution mechanisms for two providers. Worse than having one.

Even where it worked it would be the weaker design. The code would live in the
user's filter settings, so exactly as exposed as the address, but it would travel
in the message _content_ rather than the envelope. Attributing on content is the
defect being fixed here — `From` is content, which is why two Intesa customers
currently swap notifications. A subject code moves the problem one field over. It
also forfeits the fact that the address is verified by Google itself during the
forwarding flow, which is free evidence.

**Where a code does earn its place:** as the manual-forwarding fallback. A user
on a Workspace tenant that blocks external forwarding (§2.5) has no automatic
path at all, and hand-forwarding with a code in the subject is the only signal
available. But manual forwarding breaks the bank's original DKIM, so that path
can never exceed `Claimed` and always lands in review. An emergency exit, not a
mechanism.

### 2.4 Receiving

The deciding constraint is that DKIM and ARC verification needs the **raw MIME,
headers included**. Any inbound service that delivers only parsed fields is
disqualified.

| Option                                   | For                                                         | Against                                                                               |
| ---------------------------------------- | ----------------------------------------------------------- | ------------------------------------------------------------------------------------- |
| Catch-all + IMAP                         | reuses `ImapEmailReceiver` and the UID checkpoint unchanged | recipient read from `Delivered-To` / `X-Original-To`; behaviour is provider-dependent |
| Own inbound SMTP (Postfix, Haraka)       | authoritative envelope recipient, raw MIME, full control    | an MTA to operate; its availability becomes your problem                              |
| Inbound service (SES, Postmark, Mailgun) | reliability delegated                                       | must deliver raw MIME                                                                 |

Start with catch-all + IMAP: it changes nothing in the worker and leaves the
path to direct SMTP open.

**Decided (2026-09-30): Cloudflare Email Routing + an Email Worker**, the
inbound-service row without the vendor lock: the catch-all hands each message
to a Worker that POSTs the raw MIME and `message.to` (the envelope recipient)
to `/inbound/email`, HMAC-signed over both. Raw MIME is preserved for DKIM/ARC,
the recipient is authoritative rather than read from headers, and it is free.
Catch-all + IMAP stays for SelfHosted. See deploy/cloudflare.

A catch-all attracts dictionary attacks. The unguessable local part is the
defence, plus silent drop on unknown addresses and a per-address rate limit.

**Always accept in SMTP, even for unrecognised addresses, then discard.** A 5xx
on a retired address risks Google disabling a real customer's forwarding.

### 2.5 Gmail specifics

- **Gmail does not forward messages classified as spam.** Only mail reaching the
  inbox, or matching a filter, is forwarded. A bank notification filed as spam is
  never forwarded and nothing reports the failure.
  → `GmailFilterGenerator` must emit `shouldNeverSpam` = `true` alongside
  `forwardTo`. It is a documented action property of the filter XML format. One
  line, and it protects both the bank notifications and the verification probe.
- **Forwarding-address verification is mandatory and cannot be bypassed.** Google
  sends a confirmation link/code to the destination, and the filter's `forwardTo`
  only works for an address already verified through Gmail's native flow. With a
  per-mailbox address, StoCash can intercept that confirmation on the right
  address and show the code to the right user. With the shared address of §1.1
  it was unattributable — which is why this was never going to work.
- **Workspace admins can restrict forwarding to the internal domain**, in which
  case external forwarding fails silently and the verification mail is never
  delivered. Detect the never-completing verification and tell the user, instead
  of leaving the mailbox `Pending` forever. This is the segment that falls back
  to §2.3.

### 2.6 What actually authenticates a forwarded message

- **SPF always fails after forwarding, and that is expected.** It authenticates
  the envelope sender, which after a forward is the forwarder. Do not use it as
  a signal.
- **DKIM may survive.** The signature covers headers and body, not the path.
  Sources disagree on how reliably it survives Gmail forwarding specifically.
  **Measure it** — a test suite of real, anonymised, actually-forwarded messages,
  one per bank in the catalog — before resting anything on it.
- **ARC is the fallback** when a hop modifies the message. If DKIM turns out not
  to survive, ARC becomes the primary mechanism rather than the backup.

The check is: the `d=` domain of a valid DKIM signature (or a trusted ARC chain)
must match the bank domain configured on that source. This is the only
unforgeable link in the chain, and it is also what picks the source once the
address has picked the tenant (§2.1).

**Evidence levels.** Attribution is not a boolean.

| Level          | Conditions                                                  | Permitted effect                     |
| -------------- | ----------------------------------------------------------- | ------------------------------------ |
| `Verified`     | valid ingest address + valid DKIM/ARC + domain in allowlist | auto-settle, fire callback           |
| `Claimed`      | valid ingest address, signature absent or unverifiable      | `NeedsReview`, no callback           |
| `Unattributed` | unknown or retired address                                  | discarded, counted for rate limiting |

Introduce this now rather than later: it is the same scale the PSD2 tier (§10)
later extends upward, and adding a level above `Verified` changes nothing
underneath.

### 2.7 Onboarding sequence — and a bug in the current one

`NotificationSourceService.CreateAsync` sends the verification probe immediately
after persisting the source, while the filter is downloaded afterwards from a
separate endpoint (`GET /notification-sources/{id}/filter`). The probe therefore
goes out before the user could possibly have installed the filter, is not
forwarded, and verification hangs. `ResendVerificationAsync` exists as recovery,
but the default path cannot succeed.

Correct order (steps 2, 4, 5 are imposed by Google, not by us):

1. Create the `ConnectedMailbox`. `Pending`, **no probe**.
2. Show the ingest address; user adds it in Gmail as a forwarding address.
3. Google sends the confirmation to that address; StoCash intercepts it and
   displays the code to that user.
4. User pastes the code into Gmail; the address becomes verified.
5. User imports the filter XML (now including `shouldNeverSpam`).
6. **Now** send the probe. It returns through the filter and moves the source to
   `Connected`.

Steps 1–4 happen once per mailbox. Adding a second bank later re-enters at step
5, which is the payoff of §2.1.

### 2.8 Outbound deliverability

The probe is the most spam-prone message in the system: machine-generated,
contains a code, from a young domain, to a stranger. If it is filed as spam,
Gmail will not forward it (§2.5), the source never verifies, and the user
concludes the product is broken. Two failures from one cause.

Floor requirements: SPF or DKIM configured, valid PTR, TLS, RFC 5322-conformant
`From` with a sensible display name, spam complaint rate below 0.3% (target
0.1%). Below 5,000 messages/day to Gmail there is no bulk-sender obligation for
DMARC or one-click unsubscribe, but publish DMARC anyway — it protects the
domain from being spoofed, which for a financial product is the floor. Send
through an ESP on warmed shared IPs initially, not from the VPS address.

---

## 3. Domain model: the missing ledger

`Payment` (`StoCash.Domain/Payments/Payment.cs`) assumes one owner, one exact
amount, one match. `Payment.TryMarkPaid` requires `amount == Amount` exactly.
Every feature in §4 breaks at least one of those assumptions.

The deeper gap: **there is no entity for an observed transaction.** A
notification is parsed, used, and discarded. The README states that a tokenless
notification matching nothing is logged and dropped. For an open pot, where
contributions arrive without a per-person payment having been created, that is
the normal case, not an exception — the money simply does not exist in the
system.

Introduce the standard three-part split:

- **`ObservedTransaction`** — what arrived. Amount, currency, counterparty, date,
  source, evidence level (§2.6), dedup hash. Immutable, and persisted even when
  it matches nothing.
- **`PaymentRequest`** — what was asked for.
- **`Allocation`** — which part of which transaction covers which request.
  Many-to-many.

This yields partial payments, overpayments, one transfer covering two requests,
reversals, and the "arrived but unmatched" queue that does not currently exist.
It is also what makes the ledger auditable, which for an open-source financial
tool is a selling point rather than an internal detail.

**Related modelling smell.** `NeedsReview` is a `PaymentStatus`, so
`Payment.FlagForReview` moves the payment out of `Pending` and a subsequent,
better notification can no longer match it (`TryMarkPaid` returns `NotPending`).
Review is a property of the _match_, not of the _money_. Separate them.

---

## 4. Payment taxonomy: three axes, not four types

The four requested modes are combinations of three independent dimensions:

| Axis   | Values                                   |
| ------ | ---------------------------------------- |
| Payers | one / many enumerated / many open        |
| Target | fixed amount / per-head share / uncapped |
| Time   | one-off / recurring (RRULE)              |

As four types, the next feature makes eight. As three fields on
`PaymentRequest`, they stay three fields.

Recurrence is a generator of occurrences: each cycle is a child request with its
own token, otherwise March's instalment is indistinguishable from April's.

**Two group mechanisms, not one.** CLAUDE.md already records the right approach
for closed groups: one token per participant per cycle, reusing token matching
unchanged. That works for rent and shared subscriptions, where participants are
known in advance. It does **not** work for an open pot, where they are not.
There, use a single pot-level token shared by everyone, plus the ledger to sum
and display contributions as distinct transactions. Decide this now, because the
second mechanism requires §3.

**Amount salting** (10.03 / 10.07 / 10.11 per participant) resolves attribution
in groups without asking the payer for anything, and works with the existing
scorer since the salted value _is_ the expected amount.

---

## 5. The amount-independent link

`/pay/{token}` only exists for a `Payment`. The "I bought Giorgio's present, send
what you like" case has no entity.

Add a **`PayeeProfile`** with a permanent public slug, exposing the
`PayoutAccount`'s methods with no amount. It is also the product's best growth
surface, so treat it as first-class. Technically it rests on the same ledger:
transactions arrive and are attributed to the profile rather than to a request.

---

## 6. Rails

`PayoutAccount` covers IBAN, PayPal and Satispay. **Revolut is absent entirely**
despite being requested.

Prefill is not uniform, and should be modelled as a capability matrix rather
than assumed:

```
RailCapability { prefillAmount, prefillReference, deeplinkMobile, reconcilable }
```

`reconcilesAutomatically` (`web/lib/payouts/method.ts`) and `SupportsSepaQr`
(`PayoutAccount`) are the beginning of this; make it explicit.

- **PayPal** — `paypal.me/{handle}/{amount}EUR` works, and is what
  `web/lib/pay/epc.ts` does. No reference field.
- **Satispay** — `satispay.com/app/pay/{handle}`, no amount. The P2P link format
  is not stably documented; **verify before relying on it**.
- **Revolut** — links carrying an amount are created in the app and must be
  deleted and recreated to change the amount; a generic link lets the sender
  enter it. Do not assume programmatic prefill. Verify, and degrade to a generic
  link with the amount displayed on the page if it does not hold.

Link-building logic currently lives in two languages in two places
(`PayoutAccount` in the domain, `web/lib/pay/epc.ts` in the frontend).
Consolidate.

---

## 7. API and webhooks v2

The API-key + callback shape is correct and already exists. Before opening it to
third-party integrators:

- **`POST` with a JSON body, signed over the body**, instead of `GET` with URL
  placeholders. Secrets in query strings end up in access logs and `Referer`
  headers, as the README itself acknowledges.
- **Per-account secret**, not `payment.Token` (§1.4).
- **Retry with exponential backoff and a dead-letter record.** There is currently
  no retry, and the README says so. For a charity gating a dispatch on the
  callback, two minutes of downtime is a silently lost order.
- **Event types**, not a single callback. `payment.partially_paid` and
  `contribution.received` become necessary the moment §4 lands.
- **Document the asynchrony at the top of the integration guide.** Confirmation
  arrives minutes or hours later, and sometimes never. This is a bank transfer,
  not a card authorisation. Integrators must know before writing a line.

---

## 8. Documentation corrections

The README **does** document the tokenless path, in "When the token doesn't
survive", and does it well. The problem is framing, plus one real omission.

**Framing.** The lead says the token is the whole trick, and the four-step
diagram presents putting the token in the reference as _the_ mechanism. The
fallback then reads as an exception ("plenty of banks never echo the reference
back"). In Italy that is the prevailing case, not the exception. CLAUDE.md
reinforces it: "The payment token is the primary reconciliation mechanism."

The code disagrees with that story. Default weights are `Iban 3`, `Amount 2.5`,
`Reference 2`, `Counterparty 1.5`, `Date 1`, `Currency 0.5`. The reference is not
even the highest-weighted signal.

**The real omission.** `PaymentCandidateResolver.FindCandidatesAsync` selects
candidates only where the payer IBAN matches **or** amount _and_ currency match
exactly. Date, counterparty and degraded reference enter afterwards, in
`CandidateScorer`, and only _rank_. They cannot find anything on their own.

Concretely: if the bank does not echo the reference, the amount differs by one
cent (a fee, a rounding), and no expected payer IBAN was recorded, there are zero
candidates and the money vanishes. "Known limitations" currently says only that
an unmatched tokenless notification is logged and dropped, which is true but does
not say when that happens.

Three changes:

1. Present both mechanisms as equals from the lead. The token is the fast path
   when the bank echoes it; multi-signal agreement is not a degraded mode but the
   normal one for many banks.
2. State plainly what makes the tokenless path viable, because these are _user_
   actions: record the expected payer IBAN, or use a distinctive amount. Without
   one of the two there are no candidates.
3. Replace the generic "Known limitations" line with the actual candidate gate
   rule.

Remove "primary" from the CLAUDE.md sentence about the token. That instruction is
what will keep steering both code and documentation the wrong way.

---

## 9. Project structure

Keep the modular monolith and the enforced dependency direction. Add:

- **`StoCash.Rails`** — capabilities and link builders per rail (§6).
- **`Ledger/`** in Application, or its own project, for `ObservedTransaction` and
  `Allocation` (§3).
- **Move the bank catalog** from `web/lib/banks/catalog.ts` behind `GET /banks`.
  The file's own comment anticipates this; §2 makes it necessary, because a
  correction to a bank's sender pattern must apply to everyone without a frontend
  redeploy.
- **Treat `Parsing/Semantic/PrototypeCorpus` and the extraction templates as the
  project's open-source asset.** A public, versioned, tested catalog of European
  bank notification prototypes does not exist anywhere else, and the community
  will contribute to it if the contribution format is declarative and ships with
  anonymised fixtures. Document that process as a feature.

---

## 10. The premium / PSD2 seam

Do not build it now; do not preclude it either.

If `ObservedTransaction` is born with `EvidenceSource`
(`EmailNotification` | `OpenBanking` | `Manual` | `ProviderApi`) and the
`EvidenceLevel` of §2.6, then connecting a PSD2 aggregator (Tink, GoCardless,
Salt Edge) later makes it just another producer of transactions, and the matching
layer does not change. Without the ledger, the same step is a rewrite.

Two consequences to plan for now:

- A PSD2 aggregator is not self-hostable and requires contracts, so the premium
  tier splits the distribution model into open core.
- The evidence level _is_ what the premium tier sells. Having it in the free tier
  already makes the difference legible to users instead of arbitrary.

---

## 11. Sequenced work plan

1. `ConnectedMailbox` with a derived per-mailbox ingest address; attribution from
   the envelope recipient; ownership check on the token path; per-account webhook
   secret. **Security first.**
2. `shouldNeverSpam` in the Gmail filter; reorder the onboarding so the probe is
   sent last; intercept and surface Google's forwarding confirmation code.
3. DKIM/ARC verification and evidence levels, with the per-bank forwarded-message
   test corpus behind it.
4. `ObservedTransaction` + `Allocation`. Review becomes a flag, not a status.
5. `PaymentRequest` with the three axes; recurring occurrences.
6. `PayeeProfile` and the amount-independent link.
7. Rail capabilities, Revolut, bank catalog behind the API.
8. Webhooks v2: POST, retries, event types.
9. README and CLAUDE.md corrections (§8) — or earlier, since they are cheap and
   they steer everything else.

---

## Open questions to resolve before starting

- Does the bank's original DKIM survive Gmail forwarding, per bank? Until
  measured, the `Verified` level rests on an assumption.
- Does Satispay still expose a usable P2P link, and does Revolut allow
  programmatic amount prefill? Both are promised in the UI design and neither is
  confirmed.
- Catch-all + IMAP or direct inbound SMTP? Choosing early avoids rewriting the
  attribution layer twice.
- Indexed lookup or id-in-local-part for address resolution (§2.2)? The second is
  stateless but constrains the address length.
