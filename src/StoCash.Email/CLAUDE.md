# StoCash.Email — receiving

Loaded when working in this assembly. Moved from the root CLAUDE.md; the
security invariants (attribution by ingest address, the direct-connection
constraints) stay there.

Implementations:

- TestEmailReceiver — push-style, used by the dev simulation endpoint and tests.
  Registered only in Development (AddStoCashDevelopmentEmail); IEmailReceiver is
  not in the production container.
- ImapEmailReceiver — pull-style, polls a StoCash-operated IMAP mailbox for
  messages newer than the last one processed (tracked in the database, not
  via \Seen). Generic and provider-agnostic: configured via host, port,
  SSL, username and password, so it works with Gmail (via app password) or
  any other IMAP provider without provider-specific code. No vendor API
  (e.g. no Gmail API/OAuth) is used — plain IMAP protocol only.
- SmtpEmailSender — generic SMTP sender behind IEmailSender, configured the
  same way, for future outbound payment-request emails.
- ProbeLoopbackEmailSender — Development only (Development:ProbeLoopback):
  wraps the configured sender (keyed DeliveryKey) and hands the probe, and
  only the probe, to the pipeline on the mailbox's ingest address, standing in
  for the owner's filter so onboarding needs no tunnel.
- ResendEmailSender — the alternative behind IEmailSender, Resend's HTTP API.
  Exactly one sender is registered: Resend when Email:Resend:Enabled, SMTP
  otherwise.
- GmailMailboxReceiver — behind IDirectMailboxReceiver: the customers' own
  Gmail inboxes, read through the Gmail API with the read-only grant they gave
  on Google's consent screen (GmailConnectionService, IGmailAuthorization in
  StoCash.Identity). Google evaluates the query (GmailQuery: each bank's
  sender AND its keywords, `after:` the boundary, via GmailSearchTerm — the
  same term the Gmail filter uses), messages are fetched as raw MIME, and the
  boundary (MailboxCredential.WatchFrom, Gmail's internalDate) moves only when
  every match of the run was fetched, and then only past the ones processed.
  Each inbox has its own timeout. Not the operational mailbox.
- RelayedEmailReceiver — push-style, behind `POST /inbound/email`: raw MIME
  pushed by the Cloudflare Email Worker (deploy/cloudflare) with the SMTP
  envelope recipient, HMAC-signed over both (RelaySignature). Attribution uses
  that signed recipient and never the message's own Delivered-To/X-Original-To,
  which anyone able to mail an inbox can write. It resolves the one mailbox
  first (NotificationSourceResolver.LoadScopeForAsync, an indexed lookup) and
  discards unknown addresses before parsing anything, then runs the same
  EmailIngestionPipeline as IMAP. A signed message is always accepted (202),
  even for an unknown address — refusing risks the relay bouncing it, and a
  bounce can switch off a customer's Gmail forwarding. The Worker and the
  signature are in two languages; RelaySignatureTests pins a vector the
  Worker's own code produced.

Mailbox polling is idempotent: messages are never marked \Seen; instead a
single MailboxCheckpoint row per folder tracks only the last processed UID
(no per-message log — just "the last one read", by id, nothing else, in
line with the privacy/minimal-persistence rules above). Reading moves nothing:
a receiver returns a ReceivedBatch, and the runner acknowledges it after
processing, so the checkpoint advances past the messages actually handled and
stops before the first one that was not — a stop, a fault or a timeout
mid-batch leaves the rest to be read again on the next poll. Reconciliation itself is also
idempotent regardless of how many times a notification is processed.

For performance, each poll only searches UIDs above the checkpoint (a UID
range SEARCH), not the whole mailbox — cost stays proportional to new mail,
not mailbox history. The first time a folder is seen (no checkpoint row
yet), the checkpoint is bootstrapped to the folder's current tip instead of
backfilling every pre-existing message — connecting an established mailbox
starts watching from "now", not replaying its history. If UidValidity
changes (the server reassigned UIDs), the checkpoint resets to the new tip
the same way, since old UIDs are no longer comparable. Before downloading a
candidate message's full body, its envelope (From/Subject) is checked
cheaply: only messages matching a registered NotificationSource's
SenderPattern, or carrying the verification marker, are fetched in full and
returned; the rest still advance the checkpoint and are skipped before
body/PDF parsing. This mirrors the same OR condition already enforced
upstream by the generated Gmail/Sieve filters.

ImapEmailReceiver is a singleton holding one persistent, authenticated
IMAP connection reused across poll cycles — connecting and authenticating
every cycle is unnecessary read/write overhead against the mail server. A
cycle reconnects only when the existing connection actually isn't usable
(never connected yet, dropped by the server, or a command fails with a
connection-level error), retried once. Access is serialized (ImapClient
isn't safe for concurrent use); each cycle still opens its own short-lived
DbContext scope via IServiceScopeFactory, since a singleton cannot hold a
scoped DbContext directly. A whole cycle (connect/search/fetch) is bounded
by ImapReceiverOptions.CycleTimeout so a stalled connection can't hang the
background service indefinitely.

The operational mailbox is the single ingestion point regardless of how a
given account's notifications reach it: forwarded there by the user's own
mailbox filter, or received there directly (e.g. the provider's
notification address configured to this mailbox instead). Both are plain
IMAP mail to ImapEmailReceiver — no structural distinction between the two;
which one a given NotificationSource uses is just how its SenderPattern
traffic arrives, not a different code path.

Many bank notification emails never echo the transfer causale/reference back
in the email body — some only attach a PDF receipt ("contabile") that does
contain it. To handle this, both receivers extract the text layer from
PDF attachments (PdfAttachmentText over PdfTextExtractor, text-layer only,
no OCR — stays deterministic) and DeterministicEmailParser tries body, then subject, then
each attachment text in order, stopping at the first one containing a token.
Amount/provider are read from that same source text, not always the body.

## One cycle's work

The runner loads the sources once per cycle (CycleScope, lazily, shared with
the IMAP receiver that needs it to pick which mail to fetch): the mailboxes,
their sources and the sources' templates, read-only, with the sources grouped
by mailbox and each source's template labels compiled the first time a message
of that source needs them (NotificationSourceScope.MatchFor). The parser takes
that compiled match, not templates to compile.

The worker holds one DbContext for the whole batch, so the runner empties its
change tracker after every message. Whatever must outlive a message is written
by id, never through an entity that was tracked: the Gmail boundary
(MailboxCredential.WatchFrom, moved forward only by ExecuteUpdate) and the IMAP
checkpoint. The inbox is purged once at the start of a run.

## Recipient attribution

ImapMessageReader reads the recipient from Delivered-To, then X-Original-To,
then the envelope To — in that order, because the receiving MTA prepends its
own Delivered-To and a forwarded message carries the customer's own inbox
further down the chain. The derived ingest address it resolves against is
described in src/StoCash.Domain/Mailboxes/CLAUDE.md.
