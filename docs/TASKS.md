# StoCash — work plan for Claude Code

Companion to `docs/REDESIGN.md`. Section references below point into that
document.

This covers **Tasks 0–7 only**: the experiment, the steering fix, and the
security block. Do not write prompts for anything past Task 7 yet — the ledger
work (REDESIGN §3–§5) should be re-planned against the code as it exists once
these have landed, not against the code as it is today.

---

## How to run each task

1. **One task per branch, one branch per session.** This repo enforces a
   150-line file limit, `EnforceCodeStyleInBuild`, csharpier, and committed
   `packages.lock.json`. A session touching twenty files spends its time
   fighting the formatter.
2. **Ask for the plan first.** Approve it, then let it implement.
3. **Every session opens by reading** `CLAUDE.md` and `docs/REDESIGN.md`.
4. **Green before done:** `dotnet build StoCash.slnx`,
   `for p in tests/*.Tests; do dotnet test "$p"; done`,
   `dotnet csharpier check .`.
5. **Do not touch** unless the task says so: `StoCash.Email/Parsing/**`
   (deterministic and semantic parsers), `bench/**`, the benchmark figures in
   `README.md`.

### Standard preamble to paste at the top of every task prompt

```
Read CLAUDE.md and docs/REDESIGN.md before doing anything.

Constraints that fail the build if broken:
- no file over 150 lines (split into partial classes, as Payment and
  NotificationSource already do)
- tabs, width 4, max line width 100, braces on every control-flow statement
- run `dotnet csharpier format .` before finishing
- tests mirror src/ one-to-one; every behaviour change needs a test
- ports live in StoCash.Application/Abstractions, adapters in StoCash.Email or
  StoCash.Identity — never in the same folder
- StoCash.Domain has no dependencies and must stay AOT-clean

Give me the plan first. Do not write code until I approve it.
```

---

## Task 0 — Measure whether DKIM survives Gmail forwarding

**Not a coding task.** Blocks Task 6. One hour.

1. Point an MX at a test domain; a catch-all on any provider is fine.
2. From a Gmail account, set up a forwarding address on that domain and a filter
   forwarding one real bank notification.
3. Save the received message as raw `.eml`.
4. Check, per bank: is there a `DKIM-Signature` from the bank's domain, does it
   still validate, is there an `ARC-Seal` / `ARC-Authentication-Results` chain
   from Google.

Record the result in `docs/REDESIGN.md` §2.6. The answer decides whether the
`Verified` evidence level rests on DKIM or on ARC, and Task 6 cannot be
specified without it.

Keep every `.eml`. Anonymised, they become the test corpus for Task 6.

**Measuring.** `scripts/dkim-check.cs` reads the captured files and prints,
per message, every DKIM signature with its signing domain and whether it
still verifies, the ARC chain's verdict, and Google's own
`ARC-Authentication-Results` from when the message reached Gmail:

```bash
dotnet run scripts/dkim-check.cs -- ~/task0/*.eml
```

Run it the same day the messages are captured: keys are fetched live from
DNS, and a rotated selector makes a good signature look broken. What to read
in the output, per bank:

- `d=<bank domain> -> PASS` — the bank's signature survived the forward;
  `Verified` can rest on DKIM for that bank.
- bank signature `FAIL`, `ARC: chain Pass` and an `ARC-AR` line with
  `dkim=pass header.i=@<bank domain>` — Gmail altered the message but vouched
  for it on arrival; `Verified` rests on ARC, trusting Google's seal.
- neither — that bank is a `Claimed`-only source.

Capture both directions where the bank offers them (incoming transfer, card
payment received, PayPal/Satispay notice), since one bank can sign different
notices through different systems.

---

## Task 1 — Fix the steering document

**Do this by hand, not with Claude Code.** It is short, and it is what every
later session reads.

In `CLAUDE.md`:

- Remove "primary" from the reconciliation section. The token is the fast path
  when the bank echoes it; multi-signal agreement is the normal path otherwise
  (REDESIGN §8). Leaving the word in will keep steering every session wrong.
- Under "Deployment modes", add the invariant: _in `Cloud` mode, tenant
  attribution comes from the ingest address, never from the `From` header; the
  `From` header is a check, never an identifier._
- Add a line pointing at `docs/REDESIGN.md` as the source of truth for in-flight
  redesign work.

Commit `docs/REDESIGN.md` in the same change.

---

## Task 2 — `ConnectedMailbox` and the derived ingest address

REDESIGN §2.1, §2.2.

```
Introduce a ConnectedMailbox entity and a derived ingest address.

Today NotificationSource carries a loose MailboxAddress string, repeated on
every source, and the forwarding destination is a single global address
(NotificationSourceEndpoints.GetFilterAsync passes imapOptions.Value.Username).
Both go away.

Add:
- StoCash.Domain/Mailboxes/ConnectedMailbox.cs — Id, OwnerUserId, the user's own
  mailbox address, provider (Gmail/Sieve/Manual), state, CreatedAt/VerifiedAt.
  Split verification state into a ConnectedMailbox.Verification.cs partial to
  stay under 150 lines.
- StoCash.Domain/Mailboxes/IngestAddress.cs — derivation and resolution. The
  address is a pure function of the mailbox id: a version prefix plus the first
  8 bytes of HMACSHA256(serverKey, mailboxId), base32-encoded with ambiguous
  characters removed. Nothing is provisioned; a catch-all sits on the domain.
  For the inbound direction, store the local part in an indexed column on
  ConnectedMailbox and look it up. Resolution must distinguish three outcomes:
  resolved, retired (valid format, wrong key version), unknown.
- NotificationSource gains ConnectedMailboxId (required) and loses
  MailboxAddress.
- Configuration: Ingest__Domain and Ingest__ServerKey, added to .env.example and
  documented in the README configuration table.
- EF Core configuration and a migration. Migrate existing NotificationSource
  rows by creating one ConnectedMailbox per distinct (OwnerUserId,
  MailboxAddress) pair.
- API: create/list/get ConnectedMailbox; the filter endpoint now takes the
  mailbox's ingest address as ForwardToAddress.

Tests in StoCash.Domain.Tests: derivation is stable, distinct ids give distinct
addresses, a rotated key makes old addresses resolve as retired rather than
unknown, malformed local parts resolve as unknown.

Do not change attribution, parsing or reconciliation in this task. Only the
entity, the address, and the wiring.
```

---

## Task 3 — Carry the recipient through the pipeline

REDESIGN §2.4. Small and separate on purpose: it changes a shared record.

```
EmailMessage (StoCash.Application/Messaging/EmailMessage.cs) has no recipient.
Attribution needs one.

Add a DeliveredTo field to EmailMessage. ImapMessageReader populates it from
Delivered-To, falling back to X-Original-To, falling back to the envelope To.
It is nullable, because a message can arrive without one, and a null recipient
must resolve as unattributable rather than as a default.

Update the existing convenience constructor and every test fixture and caller.
No behaviour change yet — nothing reads the field in this task.
```

---

## Task 4 — Attribution from the recipient, ownership on every path

REDESIGN §1.2, §1.3. **This is the security fix.**

```
Three defects, one change.

1. NotificationSourceResolver.Match iterates every NotificationSource across
   every owner and returns the first whose SenderPattern is a substring of the
   From header. Two customers of the same bank collide: whoever registered
   @intesasanpaolo.com first receives everyone's Intesa notifications.

2. NotificationSource.MatchesSender uses an unanchored string.Contains, so
   "@intesasanpaolo.com" also matches "noreply@intesasanpaolo.com.attacker.tld".

3. ReconciliationService.ReconcileAsync skips ownerUserId on the token path,
   documented as "a token is globally unique and is itself the proof". The token
   proves which payment, not that a payment happened, and it is handed to the
   payer. Anyone holding it can settle their own payment by mail.

Change:
- EmailIngestionPipeline resolves the ConnectedMailbox from
  EmailMessage.DeliveredTo first. No mailbox resolved means the message is
  discarded — it never reaches reconciliation.
- Source matching is scoped to that mailbox's sources only.
- MatchesSender compares the domain part at a boundary: extract the domain from
  the From address and compare it whole, or require the pattern to match at an
  "@" or "." boundary. Add the regression case above as a test.
- ReconciliationService requires the resolved owner to equal
  payment.OwnerUserId on every path, token included. A token match for a
  different owner returns a new outcome (not TokenNotFound — the distinction
  matters in the logs).
- ImapMessageReader.IsRelevant also scopes to the resolved mailbox's sources.

Required tests:
- two owners with the same SenderPattern: a message delivered to owner A's
  ingest address never touches owner B's payments
- a message carrying a valid token, delivered to the wrong ingest address, does
  not settle the payment and does not fire the callback
- a message with no DeliveredTo is discarded

In SelfHosted mode none of this applies — the operator owns the mailbox. Gate on
DeploymentMode where the behaviour differs, and test both modes.
```

---

## Task 5 — Per-account webhook secret

REDESIGN §1.4. Independent of Tasks 2–4; can run in parallel.

```
PaymentCallbackNotifier signs the callback with payment.Token. The comment says
the receiver already holds it. So does the payer, who therefore can forge a
signed "paid" callback straight to the integrator.

Add a per-account webhook signing secret, issued and rotatable alongside API
keys, returned once on creation like IssuedApiKey. Sign with that instead.

Leave the GET-with-placeholders transport alone for now; moving to signed POST
bodies is a separate task (REDESIGN §7). This change is only about the key.

Update the README Callbacks section and the Postman collection.
```

---

## Task 6 — DKIM/ARC verification and evidence levels

REDESIGN §2.6. **Blocked on Task 0.**

```
Add message authenticity checking and replace the boolean notion of
attribution with three levels.

MimeKit (already present via MailKit) provides DkimVerifier and ArcVerifier.
Verification needs the original MimeMessage, which EmailMessage deliberately
does not carry — Application must stay transport-agnostic and MimeKit-free. So
compute the result in the adapter and pass a plain result value through:

- StoCash.Email/Security/MessageAuthenticator.cs — verifies DKIM and the ARC
  chain against the source's configured bank domain, returns a plain record.
- EmailMessage carries that record. ImapMessageReader populates it.
- StoCash.Domain: an EvidenceLevel enum — Verified, Claimed, Unattributed.
- Verified requires: resolved ingest address, valid DKIM or ARC, signing domain
  matching the source's allowlisted domain.
- Only Verified may auto-settle and fire a callback. Claimed goes to
  NeedsReview. Unattributed is discarded and counted for rate limiting.
- SPF is never consulted: it always fails after forwarding, by design.

Build the test corpus from the .eml files captured in Task 0, anonymised, one
per bank in web/lib/banks/catalog.ts. A bank whose signature does not survive
forwarding is a documented Claimed-only source, not a bug.
```

---

## Task 7 — Gmail filter and onboarding order

REDESIGN §2.5, §2.7.

```
Three fixes to the forwarding onboarding.

1. GmailFilterGenerator emits only hasTheWord and forwardTo. Gmail does not
   forward messages it classified as spam, so a bank notification filed as spam
   is silently never forwarded. Add the shouldNeverSpam action property set to
   true. It is a documented property of the filter XML format.

2. NotificationSourceService.CreateAsync sends the verification probe
   immediately, before the user could possibly have installed the filter, so it
   is never forwarded and verification hangs. Remove the probe from creation.
   Add an explicit "I have installed the filter, send the probe" endpoint, and
   have the UI call it as the last onboarding step.

3. Gmail requires the forwarding address to be verified through its own flow,
   and mails a confirmation code to that address. Add a branch in
   EmailIngestionPipeline that recognises Google's forwarding confirmation
   (sender forwarding-noreply@google.com), extracts the code and the link,
   stores them on the ConnectedMailbox, and exposes them through the mailbox
   API so the UI can show the code to the right user. This must run before
   source matching and must never reach reconciliation.

Also: a Workspace tenant may block external forwarding entirely, in which case
the confirmation never arrives. Surface a mailbox that has been Pending past a
threshold as "your administrator may be blocking external forwarding" rather
than leaving it Pending forever.
```

---

## Then stop

After Task 7 the security foundation is in place and the onboarding can actually
complete. Re-read REDESIGN §3–§7 against the code as it then exists and re-plan.

The ledger (`ObservedTransaction` + `Allocation`) is the next block and the
largest; it wants its own planning session, not a prompt written today.

**Before starting the rails work (REDESIGN §6): paste the real Revolut and
Satispay link formats — with an amount and without — taken from the live apps,
and make them test fixtures.** "It works" is not enough to write a link builder.
A wrong format does not raise an error; it silently sends money with the wrong
amount or to the wrong profile.
